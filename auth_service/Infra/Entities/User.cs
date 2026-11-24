namespace Infra.Entities;

public class User
{
    private User() { }

    public User(string fullName, string email)
    {
        FullName = fullName;
        Email = email;
    }

    public Guid Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
}
