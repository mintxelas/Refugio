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
    Task<ShelterEventDto> ScheduleAsync(CreateShelterEventRequest request);
    Task<ShelterEventDto?> UpdateAsync(UpdateShelterEventRequest request);
    Task<bool> DeleteAsync(int id);
}

public class ShelterEventService(IShelterEventRepository events, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IShelterEventService
{
    public async Task<List<ShelterEventDto>> GetShelterEventsAsync(DateTime? from = null, DateTime? to = null)
        => (await events.GetAllAsync(from, to)).Select(e => e.ToDto()).ToList();

    public async Task<ShelterEventDto?> GetShelterEventAsync(int id)
        => (await events.GetAsync(id))?.ToDto();

    public async Task<ShelterEventDto> ScheduleAsync(CreateShelterEventRequest request)
    {
        var shelterEvent = ShelterEvent.Schedule(
            request.Title, request.StartDateTime, request.EndDateTime,
            request.Location, request.Description, request.EventType, request.AssignedVolunteers);
        events.Add(shelterEvent);
        await UnitOfWork.SaveChangesAsync();
        return shelterEvent.ToDto();
    }

    public async Task<ShelterEventDto?> UpdateAsync(UpdateShelterEventRequest request)
    {
        var shelterEvent = await events.GetAsync(request.Id);
        if (shelterEvent is null) return null;
        shelterEvent.Update(
            request.Title, request.StartDateTime, request.EndDateTime,
            request.Location, request.Description, request.EventType, request.AssignedVolunteers);
        await UnitOfWork.SaveChangesAsync();
        return shelterEvent.ToDto();
    }

    /// <summary>Events have no restore or purge, so a delete removes the row for good.</summary>
    public Task<bool> DeleteAsync(int id) => HardDeleteAsync(() => events.GetAsync(id), events.Remove);
}
