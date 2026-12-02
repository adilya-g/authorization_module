using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExampleApplication.Controllers;

[ApiController]
[Route("account")]
public class AccountController : ControllerBase
{
    [HttpGet]
    public ContentResult Index()
    {
        return Content("""
            <!doctype html><html lang="ru"><meta charset="utf-8">
            <title>Вход в приложение</title>
            <h1>Пользователи</h1>
            <p><a href="/account/login">Войти</a></p>
            <p><a href="/account/register">Регистрация</a></p>
            <p><a href="/account/me">Профиль</a></p>
            <form method="post" action="/account/logout"><button>Выйти</button></form>
            </html>
            """, "text/html; charset=utf-8");
    }

    [HttpGet("login")]
    public IActionResult Login()
    {
        return Challenge(new AuthenticationProperties { RedirectUri = "/account/me" },
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpGet("register")]
    public IActionResult Register()
    {
        var properties = new AuthenticationProperties { RedirectUri = "/account/me" };
        properties.Items["register"] = "true";
        return Challenge(properties, OpenIdConnectDefaults.AuthenticationScheme);
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new { name = User.Identity!.Name, email = User.FindFirst("email")?.Value });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Redirect("/account");

        return SignOut(new AuthenticationProperties { RedirectUri = "/account" },
            CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme);
    }
}
