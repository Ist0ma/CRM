using CRM.Shared.Account;
using CRM.Validators;
using Xunit;

namespace CRM.Tests.UnitTests;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator;

    public RegisterRequestValidatorTests()
    {
        _validator = new RegisterRequestValidator();
    }

    [Theory]
    [InlineData("", "password", "Username is required.")]
    [InlineData("ab", "password", "Username must be at least 3 characters long.")]
    [InlineData("user", "", "Password is required.")]
    [InlineData("user", "12345", "Password must be at least 6 characters long.")]
    public void Validator_ShouldHaveError_WhenInputIsInvalid(string username, string password, string expectedErrorMessage)
    {
        // Arrange
        var request = new RegisterRequest { Username = username, Password = password };

        // Act
        var result = _validator.Validate(request);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == expectedErrorMessage);
    }

    [Fact]
    public void Validator_ShouldBeValid_WhenInputIsValid()
    {
        // Arrange
        var request = new RegisterRequest { Username = "validuser", Password = "validpassword" };

        // Act
        var result = _validator.Validate(request);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
