using TixHub.Domain.Accounts.Enums;
using TixHub.Domain.Common.Abstractions;
using TixHub.Domain.Common.Errors;

namespace TixHub.Domain.Accounts;

public sealed class User : AggregateRoot<Guid>
{
    private readonly List<Role> _roles = [];

    private User(Guid id, string firstName, string lastName, string email, string passwordHash)
        : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = DateTime.UtcNow;
    }

    private User() { } // EF Core

    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyList<Role> Roles => _roles.AsReadOnly();

    public static Result<User> Create(string firstName, string lastName, string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure<User>(Error.Validation("Email", "Email is required."));

        var user = new User(Guid.NewGuid(), firstName.Trim(), lastName.Trim(), email.Trim().ToLower(), passwordHash);
        user._roles.Add(Role.Customer);
        return user;
    }

    public Result GrantRole(Role role)
    {
        if (_roles.Contains(role))
            return Result.Failure(Error.Conflict($"Role.{role}"));
        _roles.Add(role);
        return Result.Success();
    }

    public bool HasRole(Role role) => _roles.Contains(role);

    public void Deactivate() => IsActive = false;
}
