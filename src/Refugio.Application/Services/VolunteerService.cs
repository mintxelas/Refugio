using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

public interface IVolunteerService
{
    Task<List<VolunteerDto>> GetVolunteersAsync(VolunteerStatus? status = null);
    Task<Page<VolunteerDto>> GetVolunteersPagedAsync(VolunteerStatus? status, int page, int pageSize = 25);
    Task<VolunteerDto?> GetVolunteerAsync(int id);
    Task<VolunteerDto> RegisterAsync(RegisterVolunteer command);
    Task<VolunteerDto?> UpdateAsync(UpdateVolunteer command);
    Task<VolunteerDto?> ChangeStatusAsync(int id, VolunteerStatus status);
    Task<VolunteerDto?> LoginAsync(string email, string password);
    Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword);
    Task<bool> DeleteAsync(int id);
    Task<bool> RestoreAsync(int id);
    Task<bool> PurgeAsync(int id);
    Task<List<VolunteerDto>> GetDeletedAsync();
    Task<VolunteerDto?> GetDeletedByIdAsync(int id);
}

public class VolunteerService(IVolunteerRepository volunteers, IUnitOfWork unitOfWork, IPasswordHasher passwordHasher)
    : ShelterServiceBase(unitOfWork), IVolunteerService
{
    public async Task<List<VolunteerDto>> GetVolunteersAsync(VolunteerStatus? status = null)
        => (await volunteers.GetAllAsync(status)).Select(v => v.ToDto()).ToList();

    public async Task<Page<VolunteerDto>> GetVolunteersPagedAsync(VolunteerStatus? status, int page, int pageSize = 25)
        => (await volunteers.GetPagedAsync(status, page, pageSize)).ToDto(v => v.ToDto());

    public async Task<VolunteerDto?> GetVolunteerAsync(int id)
        => (await volunteers.GetAsync(id))?.ToDto();

    public async Task<VolunteerDto> RegisterAsync(RegisterVolunteer command)
    {
        var volunteer = Volunteer.Register(
            passwordHasher, command.Name, command.Email, command.Phone, command.Role, command.Notes,
            command.CanLogin, command.Password, command.PreferredLanguage);
        await EnsureEmailFreeAsync(volunteer);
        volunteers.Add(volunteer);
        await UnitOfWork.SaveChangesAsync();
        return volunteer.ToDto();
    }

    public async Task<VolunteerDto?> UpdateAsync(UpdateVolunteer command)
    {
        var volunteer = await volunteers.GetAsync(command.Id);
        if (volunteer is null) return null;
        var wasActiveManager = volunteer.IsActiveManager();
        volunteer.Update(
            passwordHasher, command.Name, command.Email, command.Phone, command.Role, command.Notes,
            command.Status, command.CanLogin, command.NewPassword, command.PreferredLanguage);
        await EnsureEmailFreeAsync(volunteer);
        await EnsureManagerQuorumAsync(volunteer, wasActiveManager);
        await UnitOfWork.SaveChangesAsync();
        return volunteer.ToDto();
    }

    /// <summary>
    /// Manager quorum (cross-aggregate invariant): the shelter keeps at least one active manager, so a change
    /// that turns the last one into a non-manager (role, status, login or deletion) is refused.
    /// </summary>
    private async Task EnsureManagerQuorumAsync(Volunteer volunteer, bool wasActiveManager)
    {
        if (wasActiveManager && !volunteer.IsActiveManager()) await EnsureQuorumWithoutAsync(volunteer.Id);
    }

    private async Task EnsureQuorumWithoutAsync(int volunteerId)
    {
        if (!await volunteers.OtherActiveManagerExistsAsync(volunteerId))
            throw new DomainRuleViolation("The shelter needs at least one active manager.");
    }

    private async Task EnsureEmailFreeAsync(Volunteer volunteer)
    {
        if (await volunteers.EmailTakenAsync(volunteer.Email, volunteer.Id))
            throw new DomainRuleViolation($"The email {volunteer.Email} is already used by another volunteer.");
    }

    public async Task<VolunteerDto?> ChangeStatusAsync(int id, VolunteerStatus status)
    {
        var volunteer = await volunteers.GetAsync(id);
        if (volunteer is null) return null;
        var wasActiveManager = volunteer.IsActiveManager();
        volunteer.ChangeStatus(status);
        await EnsureManagerQuorumAsync(volunteer, wasActiveManager);
        await UnitOfWork.SaveChangesAsync();
        return volunteer.ToDto();
    }

    public async Task<VolunteerDto?> LoginAsync(string email, string password)
    {
        var volunteer = await volunteers.FindLoginCandidateAsync(email);
        if (volunteer is null)
        {
            // constant-time dummy to prevent email enumeration via timing
            passwordHasher.Verify(password, passwordHasher.DummyHash);
            return null;
        }
        return volunteer.VerifyPassword(password, passwordHasher) ? volunteer.ToDto() : null;
    }

    public async Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword)
    {
        var volunteer = await volunteers.GetAsync(id);
        if (volunteer is null || !volunteer.ChangePassword(currentPassword, newPassword, passwordHasher)) return false;
        await UnitOfWork.SaveChangesAsync();
        return true;
    }

    public Task<bool> DeleteAsync(int id)
        => SoftDeleteAsync(() => volunteers.GetAsync(id), volunteers.Remove,
            v => v.IsActiveManager() ? EnsureQuorumWithoutAsync(v.Id) : Task.CompletedTask);
    public Task<bool> RestoreAsync(int id) => RestoreAsync(() => volunteers.GetDeletedByIdAsync(id));
    public Task<bool> PurgeAsync(int id) => PurgeAsync(() => volunteers.GetDeletedByIdAsync(id), volunteers.RemovePermanently);

    public async Task<List<VolunteerDto>> GetDeletedAsync()
        => (await volunteers.GetDeletedAsync()).Select(v => v.ToDto()).ToList();

    public async Task<VolunteerDto?> GetDeletedByIdAsync(int id)
        => (await volunteers.GetDeletedByIdAsync(id))?.ToDto();
}
