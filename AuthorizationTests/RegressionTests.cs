using System.ComponentModel.DataAnnotations;
using ExampleApplication.DTO;
using ExampleApplication.Helpers;
using ProductService.DTOs;
using Xunit;

namespace AuthorizationTests;

public class RegressionTests
{
    [Theory]
    [InlineData("FirstName", 100, true)]
    [InlineData("FirstName", 101, false)]
    [InlineData("LastName", 100, true)]
    [InlineData("LastName", 101, false)]
    public void RegistrationNameLengthMatchesDatabase(string field, int length, bool expected)
    {
        var dto = new RegisterDto { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com", RawPassword = "password123" };
        typeof(RegisterDto).GetProperty(field)!.SetValue(dto, new string('A', length));
        Assert.Equal(expected, Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }

    [Theory]
    [InlineData("not-an-email", false)]
    [InlineData("alice@", false)]
    [InlineData("alice@example.com", true)]
    public void RegistrationValidatesEmail(string email, bool expected)
    {
        var dto = new RegisterDto { FirstName = "Alice", LastName = "Smith", Email = email, RawPassword = "password123" };
        Assert.Equal(expected, Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }

    [Fact]
    public void DateWithoutTimezoneIsUtc()
    {
        var input = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);
        var result = ValidationHelper.ToUtc(input);
        Assert.Equal(DateTimeKind.Utc, result.Kind);
        Assert.Equal(input.Ticks, result.Ticks);
    }

    [Fact]
    public void UtcDateDoesNotChange()
    {
        var input = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(input, ValidationHelper.ToUtc(input));
    }

    [Fact]
    public void LocalDateIsConvertedToUtc()
    {
        var input = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
        Assert.Equal(input.ToUniversalTime(), ValidationHelper.ToUtc(input));
    }

    [Fact]
    public void NewProductCanHaveNoDescription()
    {
        var dto = new ProductCreateDto { Name = "Book", Price = 10, Category = "Books" };
        Assert.Equal(string.Empty, dto.MapToEntity().Description);
    }

    [Fact]
    public void UpdatedProductCanHaveNoDescription()
    {
        var dto = new ProductUpdateDto { Id = Guid.NewGuid(), Name = "Book", Price = 10, Category = "Books" };
        Assert.Equal(string.Empty, dto.MapToEntity().Description);
    }
}
