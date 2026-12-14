using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

public interface IShelterEventService
{
    Task<List<ShelterEventDto>> GetShelterEventsAsync(DateTime? from = null, DateTime? to = null);
    Task<ShelterEventDto?> GetShelterEventAsync(int id);
    Task<ShelterEventDto> ScheduleAsync(ScheduleShelterEvent command);
    Task<ShelterEventDto?> UpdateAsync(UpdateShelterEvent command);
    Task<bool> DeleteAsync(int id);
}

public class ShelterEventService(IShelterEventRepository events, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IShelterEventService
{
    public async Task<List<ShelterEventDto>> GetShelterEventsAsync(DateTime? from = null, DateTime? to = null)
        => (await events.GetAllAsync(from, to)).Select(e => e.ToDto()).ToList();

    public async Task<ShelterEventDto?> GetShelterEventAsync(int id)
        => (await events.GetAsync(id))?.ToDto();

    public async Task<ShelterEventDto> ScheduleAsync(ScheduleShelterEvent command)
    {
        var shelterEvent = ShelterEvent.Schedule(
            command.Title, command.StartDateTime, command.EndDateTime,
            command.Location, command.Description, command.EventType, command.AssignedVolunteers);
        events.Add(shelterEvent);
        await UnitOfWork.SaveChangesAsync();
        return shelterEvent.ToDto();
    }

    public async Task<ShelterEventDto?> UpdateAsync(UpdateShelterEvent command)
    {
        var shelterEvent = await events.GetAsync(command.Id);
        if (shelterEvent is null) return null;
        shelterEvent.Update(
            command.Title, command.StartDateTime, command.EndDateTime,
            command.Location, command.Description, command.EventType, command.AssignedVolunteers);
        await UnitOfWork.SaveChangesAsync();
        return shelterEvent.ToDto();
    }

    /// <summary>Events have no restore or purge, so a delete removes the row for good.</summary>
    public Task<bool> DeleteAsync(int id) => HardDeleteAsync(() => events.GetAsync(id), events.Remove);
}
