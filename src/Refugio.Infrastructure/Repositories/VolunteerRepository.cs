using Microsoft.EntityFrameworkCore;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Helpers;
using Refugio.Domain.Repositories;
using Refugio.Infrastructure.Data;

namespace Refugio.Infrastructure.Repositories;

public class VolunteerRepository(ShelterDbContext db) : EfSoftDeleteRepository<Volunteer>(db), IVolunteerRepository
{
    private IQueryable<Volunteer> Filter(VolunteerStatus? status)
    {
        var query = Db.Volunteers.AsQueryable();
        if (status.HasValue) query = query.Where(v => v.Status == status);
        return query.OrderBy(v => v.Name);
    }

    public Task<List<Volunteer>> GetAllAsync(VolunteerStatus? status = null)
        => Filter(status).ToListAsync();

    public Task<Page<Volunteer>> GetPagedAsync(VolunteerStatus? status, int page, int pageSize)
        => Filter(status).ToPageAsync(page, pageSize);

    public Task<Volunteer?> FindLoginCandidateAsync(string email)
    {
        var normalized = Volunteer.NormalizeEmail(email);
        return Db.Volunteers.FirstOrDefaultAsync(v => v.Email == normalized && v.CanLogin && v.Status == VolunteerStatus.Active);
    }

    public Task<bool> OtherActiveManagerExistsAsync(int exceptId)
        => Db.Volunteers.AnyAsync(v => v.Id != exceptId && v.Role == Roles.Manager
                                       && v.Status == VolunteerStatus.Active && v.CanLogin);

    public Task<bool> EmailTakenAsync(string email, int exceptId = 0)
    {
        var normalized = Volunteer.NormalizeEmail(email);
        return Db.Volunteers.IgnoreQueryFilters().AnyAsync(v => v.Email == normalized && v.Id != exceptId);
    }
}
