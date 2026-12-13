using Refugio.Domain.Common;
using Refugio.Domain.Helpers;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for a shelter volunteer, including the optional login credentials.
/// Credential rules live here: no login → no password hash and no preferred language.
/// </summary>
public class Volunteer : SoftDeletableEntity, IAggregateRoot
{
    public const int MinPasswordLength = 6;

    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Phone { get; private set; }
    public string Role { get; private set; } = "";
    public VolunteerStatus Status { get; private set; } = VolunteerStatus.Active;
    public DateTime JoinDate { get; private set; } = DateTime.UtcNow;
    public string? Notes { get; private set; }
    public bool CanLogin { get; private set; }
    public string? PasswordHash { get; private set; }
    public string? PreferredLanguage { get; private set; }

    private Volunteer() { }

    public static Volunteer Register(
        string name, string email, string? phone, string role, string? notes,
        bool canLogin = false, string? password = null, string? preferredLanguage = null,
        VolunteerStatus status = VolunteerStatus.Active, DateTime? joinDate = null)
    {
        ValidateRole(role);
        var volunteer = new Volunteer
        {
            Name = name,
            Email = NormalizeEmail(email),
            Phone = phone,
            Role = role,
            Notes = notes,
            Status = status,
            JoinDate = joinDate ?? DateTime.UtcNow
        };
        volunteer.SetCredentials(canLogin, password, preferredLanguage);
        return volunteer;
    }

    public void Update(
        string name, string email, string? phone, string role, string? notes,
        VolunteerStatus status, bool canLogin, string? newPassword = null, string? preferredLanguage = null)
    {
        ValidateRole(role);
        if (canLogin && !string.IsNullOrWhiteSpace(newPassword)) ValidatePassword(newPassword);
        if (canLogin && string.IsNullOrWhiteSpace(newPassword) && PasswordHash is null)
            throw new ArgumentException("A password is required to enable login.");
        Name = name;
        Email = NormalizeEmail(email);
        Phone = phone;
        Role = role;
        Notes = notes;
        Status = status;
        CanLogin = canLogin;
        PreferredLanguage = canLogin ? preferredLanguage : null;
        if (canLogin && !string.IsNullOrWhiteSpace(newPassword))
            PasswordHash = PasswordHelper.Hash(newPassword);
        else if (!canLogin)
            PasswordHash = null;
    }

    /// <summary>A manager who can act: Manager role, Active status and allowed to log in.</summary>
    public bool IsActiveManager() => ActiveManagerSpecification.IsSatisfiedBy(this);

    /// <summary>
    /// Changes the status. The manager-quorum rule (the shelter keeps at least one active
    /// manager) is cross-aggregate — it needs to count other volunteers — so the caller
    /// enforces it; VolunteerService does via EnsureManagerQuorumAsync.
    /// </summary>
    public void ChangeStatus(VolunteerStatus status) => Status = status;

    /// <summary>
    /// Changes the role. Same quorum responsibility as <see cref="ChangeStatus"/>; the only
    /// production caller is DatabaseInitializer's startup role normalization, which can never
    /// demote the last active manager (only "Shelter Manager" maps away from Manager).
    /// </summary>
    public void ChangeRole(string role)
    {
        ValidateRole(role);
        Role = role;
    }


    public void EnableLogin(string password)
    {
        ValidatePassword(password);
        CanLogin = true;
        PasswordHash = PasswordHelper.Hash(password);
    }

    public bool VerifyPassword(string password)
        => PasswordHash is not null && PasswordHelper.Verify(password, PasswordHash);

    /// <summary>Changes the password only when the current one verifies.</summary>
    public bool ChangePassword(string currentPassword, string newPassword)
    {
        if (!VerifyPassword(currentPassword)) return false;
        ValidatePassword(newPassword);
        PasswordHash = PasswordHelper.Hash(newPassword);
        return true;
    }

    /// <summary>Emails are identities: stored and compared trimmed and lower-case.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static void ValidatePassword(string password)
    {
        if (password.Length < MinPasswordLength)
            throw new ArgumentException($"Password must be at least {MinPasswordLength} characters.");
    }

    private static void ValidateRole(string role)
    {
        if (role != Roles.Manager && role != Roles.Volunteer)
            throw new ArgumentException($"Role must be '{Roles.Manager}' or '{Roles.Volunteer}'.");
    }

    private void SetCredentials(bool canLogin, string? password, string? preferredLanguage)
    {
        if (canLogin && !string.IsNullOrWhiteSpace(password)) ValidatePassword(password);
        CanLogin = canLogin;
        PreferredLanguage = canLogin ? preferredLanguage : null;
        PasswordHash = canLogin && !string.IsNullOrWhiteSpace(password)
            ? PasswordHelper.Hash(password)
            : null;
    }
}

public enum VolunteerStatus { Active, Inactive, Pending }
