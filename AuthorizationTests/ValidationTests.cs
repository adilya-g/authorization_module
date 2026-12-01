using System.ComponentModel.DataAnnotations;
using ExampleApplication.DTO;
using ExampleApplication.Helpers;
using ExampleApplication.Entity;
using ExampleApplication.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AuthorizationTests;

public class ValidationTests
{
    [Theory]
    [InlineData(null, 1, false)]
    [InlineData(1, null, false)]
    [InlineData(null, null, false)]
    [InlineData(2, 1, false)]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, true)]
    public void PeriodValidation(int? start, int? end, bool expected)
    {
        DateTime? from = start.HasValue ? new DateTime(2026, 1, start.Value) : null;
        DateTime? to = end.HasValue ? new DateTime(2026, 1, end.Value) : null;
        var result = ValidationHelper.TryValidatePeriod(from, to, out var error);
        Assert.Equal(expected, result);
        Assert.Equal(expected, error == null);
    }

    [Theory]
    [InlineData("FirstName", "")]
    [InlineData("FirstName", "ab")]
    [InlineData("LastName", "")]
    [InlineData("LastName", "ab")]
    [InlineData("Email", "")]
    [InlineData("Email", "ab")]
    [InlineData("RawPassword", "")]
    [InlineData("RawPassword", "12345")]
    public void RegisterRejectsInvalidField(string field, string value)
    {
        var dto = new RegisterDto { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com", RawPassword = "password123" };
        typeof(RegisterDto).GetProperty(field)!.SetValue(dto, value);
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }

    [Theory]
    [InlineData("", "password123")]
    [InlineData("ab", "password123")]
    [InlineData("alice@example.com", "")]
    [InlineData("alice@example.com", "12345")]
    public void LoginRejectsInvalidInput(string email, string password)
    {
        var dto = new LoginDto { email = email, password = password };
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }

    [Theory]
    [InlineData("password123", true)]
    [InlineData("wrongPassword", false)]
    public void PasswordVerification(string password, bool expected)
    {
        var user = new User { Email = "alice@example.com" };
        user.HashedPassword = new PasswordHasher<User>().HashPassword(user, "password123");
        var service = new AuthorizationService(null!, NullLogger<AuthorizationService>.Instance);
        Assert.Equal(expected, service.VerifyPassword(password, user));
    }
}
