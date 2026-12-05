using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using ExampleApplication.Service;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Sinks.OpenSearch;

var builder = WebApplication.CreateBuilder(args);

var openSearchUri = builder.Configuration["OpenSearch:NodeUri"];
var osUsername = builder.Configuration["OpenSearch:Username"];
var osPassword = builder.Configuration["OpenSearch:Password"];
var indexFormat = builder.Configuration["OpenSearch:IndexFormat"];

var openSearchOptions = new OpenSearchSinkOptions(new Uri(openSearchUri!))
{
    IndexFormat = indexFormat,
    ModifyConnectionSettings = c => c
        .BasicAuthentication(osUsername!, osPassword!)
        .ServerCertificateValidationCallback((o, cert, chain, errors) => true)
};

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.OpenSearch(openSearchOptions)
    .CreateLogger();


builder.Host.UseSerilog();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = builder.Configuration["Keycloak:Authority"];
        options.MetadataAddress = builder.Configuration["Keycloak:MetadataAddress"];
        options.ClientId = "example-app";
        options.ResponseType = "code";
        options.UsePkce = true;
        options.SaveTokens = true;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.GetClaimsFromUserInfoEndpoint = true;
        options.MapInboundClaims = false;
        if (builder.Environment.IsDevelopment())
        {
            options.ResponseMode = "query";
            options.NonceCookie.SameSite = SameSiteMode.Lax;
            options.CorrelationCookie.SameSite = SameSiteMode.Lax;
            options.NonceCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        }
        options.TokenValidationParameters.NameClaimType = "preferred_username";
        options.Events.OnRedirectToIdentityProvider = context =>
        {
            if (context.Properties.Items.ContainsKey("register"))
                context.ProtocolMessage.IssuerAddress = context.ProtocolMessage.IssuerAddress.Replace("/auth", "/registrations");
            return Task.CompletedTask;
        };
    });
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddHttpClient<KeycloakService>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Keycloak:InternalUrl"]
        ?? "http://localhost:8080/"));

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Keycloak:EnableApiLoginOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<KeycloakService>().EnableApiLoginAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.ExpandAllTags());
    app.MapGet("/", () => Results.Redirect("/scalar/v1"))
        .ExcludeFromDescription();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
