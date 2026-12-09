using auth_service.Features.Register;

namespace auth_service.Tests.Register;

public class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    private static RegisterCommand Valid() => new("Test User", "test@example.com", "Password123");

    [Fact]
    public void Valid_command_passes()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_full_name_fails(string fullName)
    {
        AssertFailsOn(Valid() with { FullName = fullName }, nameof(RegisterCommand.FullName));
    }

    [Fact]
    public void Full_name_over_150_characters_fails()
    {
        AssertFailsOn(Valid() with { FullName = new string('a', 151) }, nameof(RegisterCommand.FullName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Invalid_email_fails(string email)
    {
        AssertFailsOn(Valid() with { Email = email }, nameof(RegisterCommand.Email));
    }

    [Fact]
    public void Email_over_256_characters_fails()
    {
        var email = new string('a', 250) + "@example.com";
        AssertFailsOn(Valid() with { Email = email }, nameof(RegisterCommand.Email));
    }

    [Theory]
    [InlineData("")]           // empty
    [InlineData("Pass12")]     // too short
    [InlineData("password123")] // no uppercase
    [InlineData("Passwordxyz")] // no digit
    public void Weak_password_fails(string password)
    {
        AssertFailsOn(Valid() with { Password = password }, nameof(RegisterCommand.Password));
    }

    private void AssertFailsOn(RegisterCommand command, string property)
    {
        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == property);
    }
}
