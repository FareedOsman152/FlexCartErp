namespace auth_service.Features.Register;

public sealed class EmailAlreadyRegisteredException(string email)
    : Exception("Email is already registered.")
{
    public string Email { get; } = email;
}
