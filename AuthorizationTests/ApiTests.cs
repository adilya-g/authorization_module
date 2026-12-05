using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Protocols;

namespace AuthorizationTests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    public ApiTests(WebApplicationFactory<Program> factory)
    {
        client = factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IDataProtectionProvider>();
                    services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
                    services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
                    {
                        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(new OpenIdConnectConfiguration
                        {
                            Issuer = "http://localhost:8080/realms/example",
                            AuthorizationEndpoint = "http://localhost:8080/realms/example/protocol/openid-connect/auth"
                        });
                    });
                });
            })
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [Theory]
    [InlineData("POST", "register", "{}")]
    [InlineData("POST", "register", "{\"firstName\":\"ab\"}")]
    [InlineData("POST", "register", "null")]
    [InlineData("POST", "login", "{}")]
    [InlineData("POST", "login", "{\"email\":\"ab\",\"password\":\"123\"}")]
    [InlineData("POST", "login", "null")]
    [InlineData("PUT", "user", "{}")]
    [InlineData("PUT", "user", "null")]
    public async Task InvalidRequestReturnsBadRequest(string method, string route, string body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/Authorization/" + route);
        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("login", "/protocol/openid-connect/auth?")]
    [InlineData("register", "/protocol/openid-connect/registrations?")]
    public async Task AccountRedirectsToKeycloak(string action, string endpoint)
    {
        using var response = await client.GetAsync("/account/" + action);
        Assert.True(response.StatusCode == HttpStatusCode.Redirect,
            $"Expected redirect, received {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var location = response.Headers.Location!.ToString();
        Assert.Contains(endpoint, location);
        Assert.Contains("client_id=example-app", location);
        Assert.Contains("code_challenge=", location);
    }

    [Fact]
    public async Task ProfileRequiresLogin()
    {
        using var response = await client.GetAsync("/account/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UserListRequiresLogin()
    {
        using var response = await client.GetAsync("/api/Authorization/users/created/period?startDate=2026-01-01&endDate=2027-01-01");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UserDeletionRequiresLogin()
    {
        using var response = await client.DeleteAsync("/api/Authorization/user/123");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AccountPageIsAvailable()
    {
        var html = await client.GetStringAsync("/account");
        Assert.Contains("/account/register", html);
        Assert.Contains("/account/login", html);
    }

    [Fact]
    public async Task RootRedirectsToDocumentation()
    {
        using var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/scalar/v1", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task OpenApiContainsAllControllerEndpoints()
    {
        using var response = await client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        Assert.Equal(6, paths.EnumerateObject().Count(path => path.Name.StartsWith("/api/Authorization")));
        Assert.True(paths.GetProperty("/api/Authorization/login").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/Authorization/register").TryGetProperty("post", out _));
    }
}
