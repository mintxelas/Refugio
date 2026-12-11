using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Domain.Repositories;

public interface IVolunteerRepository : ISoftDeleteRepository<Volunteer>
{
    Task<List<Volunteer>> GetAllAsync(VolunteerStatus? status = null);
    Task<Page<Volunteer>> GetPagedAsync(VolunteerStatus? status, int page, int pageSize);
    /// <summary>The volunteer matching the email who is allowed to log in, or null.</summary>
    Task<Volunteer?> FindLoginCandidateAsync(string email);
    /// <summary>Whether another volunteer, deleted ones included, already uses this normalized email.</summary>
    Task<bool> EmailTakenAsync(string email, int exceptId = 0);
    /// <summary>Whether any live volunteer other than <paramref name="exceptId"/> is an active manager.</summary>
    Task<bool> OtherActiveManagerExistsAsync(int exceptId);
}
