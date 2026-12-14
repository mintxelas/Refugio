using Refugio.Domain.Common;
using Refugio.Domain.Helpers;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for a shelter volunteer, including the optional login credentials.
/// Credential rules live here: no login → no password hash and no preferred language.
/// Hashing itself is delegated to an <see cref="IPasswordHasher"/> passed into each
/// method that touches a password — the aggregate owns the rules, not the algorithm.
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
        IPasswordHasher passwordHasher,
        string name, string email, string? phone, string role, string? notes,
        bool canLogin = false, string? password = null, string? preferredLanguage = null,
        VolunteerStatus status = VolunteerStatus.Active, DateTime? joinDate = null)
    {
        ValidateRole(role);
        var volunteer = new Volunteer();
        volunteer.ApplyCredentials(canLogin, password, preferredLanguage, passwordHasher);
        volunteer.Name = name;
        volunteer.Email = NormalizeEmail(email);
        volunteer.Phone = phone;
        volunteer.Role = role;
        volunteer.Notes = notes;
        volunteer.Status = status;
        volunteer.JoinDate = joinDate ?? DateTime.UtcNow;
        return volunteer;
    }

    public void Update(
        IPasswordHasher passwordHasher,
        string name, string email, string? phone, string role, string? notes,
        VolunteerStatus status, bool canLogin, string? newPassword = null, string? preferredLanguage = null)
    {
        ValidateRole(role);
        ApplyCredentials(canLogin, newPassword, preferredLanguage, passwordHasher);
        Name = name;
        Email = NormalizeEmail(email);
        Phone = phone;
        Role = role;
        Notes = notes;
        Status = status;
    }

    /// <summary>
    /// The one credentials rule, for Register and Update: no login means no hash and no language;
    /// login needs a password (a new valid one, or the one already stored). Validates before it
    /// changes anything.
    /// </summary>
    private void ApplyCredentials(bool canLogin, string? newPassword, string? preferredLanguage, IPasswordHasher passwordHasher)
    {
        var hasNewPassword = !string.IsNullOrWhiteSpace(newPassword);
        if (canLogin && hasNewPassword) ValidatePassword(newPassword!);
        if (canLogin && !hasNewPassword && PasswordHash is null)
            throw new InvalidInputException("A password is required to enable login.");
        CanLogin = canLogin;
        PreferredLanguage = canLogin ? preferredLanguage : null;
        if (!canLogin) PasswordHash = null;
        else if (hasNewPassword) PasswordHash = passwordHasher.Hash(newPassword!);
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

    public bool VerifyPassword(string password, IPasswordHasher passwordHasher)
        => PasswordHash is not null && passwordHasher.Verify(password, PasswordHash);

    /// <summary>Changes the password only when the current one verifies.</summary>
    public bool ChangePassword(string currentPassword, string newPassword, IPasswordHasher passwordHasher)
    {
        if (!VerifyPassword(currentPassword, passwordHasher)) return false;
        ValidatePassword(newPassword);
        PasswordHash = passwordHasher.Hash(newPassword);
        return true;
    }

    /// <summary>Emails are identities: stored and compared trimmed and lower-case.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static void ValidatePassword(string password)
    {
        if (password.Length < MinPasswordLength)
            throw new InvalidInputException($"Password must be at least {MinPasswordLength} characters.");
    }

    private static void ValidateRole(string role)
    {
        if (role != Roles.Manager && role != Roles.Volunteer)
            throw new InvalidInputException($"Role must be '{Roles.Manager}' or '{Roles.Volunteer}'.");
    }
}

public enum VolunteerStatus { Active, Inactive, Pending }
