using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ExampleApplication.DTO;

namespace ExampleApplication.Service;

public class KeycloakService(HttpClient http, IConfiguration config)
{
    private const string UsersPath = "admin/realms/example/users";

    public async Task<string?> RegisterAsync(RegisterDto dto)
    {
        using var request = await AdminRequest(HttpMethod.Post, UsersPath);
        request.Content = JsonContent.Create(new
        {
            username = dto.Email, email = dto.Email, firstName = dto.FirstName, lastName = dto.LastName,
            enabled = true,
            credentials = new[] { new { type = "password", value = dto.RawPassword, temporary = false } }
        });
        using var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Conflict) return null;
        response.EnsureSuccessStatusCode();
        return response.Headers.Location?.Segments.LastOrDefault();
    }

    public async Task<string?> LoginAsync(string email, string password)
    {
        using var response = await http.PostAsync("realms/example/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password", ["client_id"] = "example-app",
                ["username"] = email, ["password"] = password, ["scope"] = "openid"
            }));
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized) return null;
        response.EnsureSuccessStatusCode();
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return body.RootElement.GetProperty("access_token").GetString();
    }

    public async Task<string?> GetTokenUserIdAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        using var request = new HttpRequestMessage(HttpMethod.Get, "realms/example/protocol/openid-connect/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return null;
        response.EnsureSuccessStatusCode();
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return body.RootElement.GetProperty("sub").GetString();
    }

    public async Task<int> UpdateAsync(UserDto dto)
    {
        using var getRequest = await AdminRequest(HttpMethod.Get, $"{UsersPath}/{dto.UserId}");
        using var getResponse = await http.SendAsync(getRequest);
        if (getResponse.StatusCode == HttpStatusCode.NotFound) return 404;
        getResponse.EnsureSuccessStatusCode();
        var user = await getResponse.Content.ReadFromJsonAsync<KeycloakUser>();
        if (user == null) return 404;
        user.Username = dto.Email;
        user.Email = dto.Email;
        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;
        user.Attributes ??= [];
        user.Attributes["updatedAt"] = [DateTime.UtcNow.ToString("O")];
        using var putRequest = await AdminRequest(HttpMethod.Put, $"{UsersPath}/{dto.UserId}");
        putRequest.Content = JsonContent.Create(user);
        using var putResponse = await http.SendAsync(putRequest);
        if (putResponse.StatusCode == HttpStatusCode.Conflict) return 409;
        putResponse.EnsureSuccessStatusCode();
        return 200;
    }

    public async Task<bool> DeleteAsync(string userId)
    {
        using var request = await AdminRequest(HttpMethod.Delete, $"{UsersPath}/{userId}");
        using var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<List<KeycloakUser>> GetUsersAsync()
    {
        var users = new List<KeycloakUser>();
        while (true)
        {
            using var request = await AdminRequest(HttpMethod.Get, $"{UsersPath}?first={users.Count}&max=100");
            using var response = await http.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<List<KeycloakUser>>() ?? [];
            users.AddRange(page);
            if (page.Count < 100) return users;
        }
    }

    public async Task EnableApiLoginAsync()
    {
        using var listRequest = await AdminRequest(HttpMethod.Get, "admin/realms/example/clients?clientId=example-app");
        using var listResponse = await http.SendAsync(listRequest);
        listResponse.EnsureSuccessStatusCode();
        var clients = await listResponse.Content.ReadFromJsonAsync<JsonArray>();
        var id = clients?.FirstOrDefault()?["id"]?.GetValue<string>()
            ?? throw new InvalidOperationException("Keycloak client example-app was not found");
        using var getRequest = await AdminRequest(HttpMethod.Get, $"admin/realms/example/clients/{id}");
        using var getResponse = await http.SendAsync(getRequest);
        getResponse.EnsureSuccessStatusCode();
        var client = await getResponse.Content.ReadFromJsonAsync<JsonObject>()
            ?? throw new InvalidOperationException("Keycloak client configuration is empty");
        if (client["directAccessGrantsEnabled"]?.GetValue<bool>() == true) return;
        client["directAccessGrantsEnabled"] = true;
        using var putRequest = await AdminRequest(HttpMethod.Put, $"admin/realms/example/clients/{id}");
        putRequest.Content = JsonContent.Create(client);
        using var putResponse = await http.SendAsync(putRequest);
        putResponse.EnsureSuccessStatusCode();
    }

    private async Task<HttpRequestMessage> AdminRequest(HttpMethod method, string path)
    {
        var username = config["Keycloak:AdminUsername"] ?? throw new InvalidOperationException("Keycloak admin username is not configured");
        var password = config["Keycloak:AdminPassword"] ?? throw new InvalidOperationException("Keycloak admin password is not configured");
        using var response = await http.PostAsync("realms/master/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password", ["client_id"] = "admin-cli",
                ["username"] = username, ["password"] = password
            }));
        response.EnsureSuccessStatusCode();
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var token = body.RootElement.GetProperty("access_token").GetString();
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}

public class KeycloakUser
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("username")] public string? Username { get; set; }
    [JsonPropertyName("firstName")] public string? FirstName { get; set; }
    [JsonPropertyName("lastName")] public string? LastName { get; set; }
    [JsonPropertyName("email")] public string? Email { get; set; }
    [JsonPropertyName("createdTimestamp")] public long? CreatedTimestamp { get; set; }
    [JsonPropertyName("attributes")] public Dictionary<string, string[]> Attributes { get; set; } = [];

    [JsonIgnore]
    public DateTime? CreatedAt => CreatedTimestamp.HasValue
        ? DateTimeOffset.FromUnixTimeMilliseconds(CreatedTimestamp.Value).UtcDateTime : null;

    [JsonIgnore]
    public DateTime? UpdatedAt => Attributes != null && Attributes.TryGetValue("updatedAt", out var values)
        && values.Length > 0 && DateTime.TryParse(values[0], null,
            System.Globalization.DateTimeStyles.RoundtripKind, out var date)
            ? date.ToUniversalTime() : CreatedAt;

    public UserDto ToDto() => new()
    {
        UserId = Id ?? string.Empty, FirstName = FirstName ?? string.Empty,
        LastName = LastName ?? string.Empty, Email = Email ?? string.Empty
    };
}
