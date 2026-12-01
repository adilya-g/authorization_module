using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AuthorizationTests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    public ApiTests(WebApplicationFactory<Program> factory)
    {
        client = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"))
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
        Assert.Equal(6, paths.EnumerateObject().Count());
        Assert.True(paths.GetProperty("/api/Authorization/login").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/Authorization/register").TryGetProperty("post", out _));
    }
}
