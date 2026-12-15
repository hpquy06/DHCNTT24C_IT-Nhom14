using LabDesk.Domain.Enums;

namespace LabDesk.Domain.Entities;

public class User
{
    public int Id { get; private set; }
    public string Username { get; private set; } = "";
    public string FullName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; private set; }

    private User() { }

    public User(string username, string fullName, string passwordHash, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.");

        Username = username;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
    }
}