using System.ComponentModel.DataAnnotations;
using ExampleApplication.DTO;
using ExampleApplication.Helpers;
using ExampleApplication.Service;
using Microsoft.AspNetCore.Mvc;

namespace ExampleApplication.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthorizationController(KeycloakService keycloak) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var id = await keycloak.RegisterAsync(dto);
        return id == null
            ? Conflict(new { message = "Пользователь с таким email уже существует" })
            : Ok(new { message = "Регистрация успешна", userId = id });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var token = await keycloak.LoginAsync(dto.email, dto.password);
        if (token == null) return Unauthorized();
        var id = await keycloak.GetTokenUserIdAsync(token);
        return Ok(new { message = "Успешный вход", userId = id, accessToken = token, tokenType = "Bearer" });
    }

    [HttpPut("user")]
    public async Task<IActionResult> EditUser(UserDto dto)
    {
        var currentUserId = await CurrentUserId();
        if (currentUserId == null) return Unauthorized();
        if (currentUserId != dto.UserId) return Forbid();
        var status = await keycloak.UpdateAsync(dto);
        return status switch
        {
            404 => NotFound(new { message = "Пользователь не найден" }),
            409 => Conflict(new { message = "Пользователь с таким email уже существует" }),
            _ => Ok(new { message = "Пользователь обновлен" })
        };
    }

    [HttpDelete("user/{userId}")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var currentUserId = await CurrentUserId();
        if (currentUserId == null) return Unauthorized();
        if (currentUserId != userId) return Forbid();
        return await keycloak.DeleteAsync(userId)
            ? Ok(new { message = "Пользователь удален" })
            : NotFound(new { message = "Пользователь не найден" });
    }

    [HttpGet("users/created/period")]
    public Task<IActionResult> GetUsersByCreatedPeriod([FromQuery, Required] DateTime startDate, [FromQuery, Required] DateTime endDate)
        => GetUsersByPeriod(startDate, endDate, false);

    [HttpGet("users/updated/period")]
    public Task<IActionResult> GetUsersByUpdatedPeriod([FromQuery, Required] DateTime startDate, [FromQuery, Required] DateTime endDate)
        => GetUsersByPeriod(startDate, endDate, true);

    private async Task<IActionResult> GetUsersByPeriod(DateTime startDate, DateTime endDate, bool updated)
    {
        if (!ValidationHelper.TryValidatePeriod(startDate, endDate, out var error)) return BadRequest(error);
        if (await CurrentUserId() == null) return Unauthorized();
        var start = ValidationHelper.ToUtc(startDate);
        var end = ValidationHelper.ToUtc(endDate);
        var users = await keycloak.GetUsersAsync();
        var result = users.Where(user =>
        {
            var date = updated ? user.UpdatedAt : user.CreatedAt;
            return date >= start && date <= end;
        }).Select(user => user.ToDto()).ToList();
        return Ok(result);
    }

    private Task<string?> CurrentUserId()
    {
        var header = Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? keycloak.GetTokenUserIdAsync(header[7..].Trim())
            : Task.FromResult<string?>(null);
    }
}
