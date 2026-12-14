using Microsoft.EntityFrameworkCore;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;
using Refugio.Infrastructure.Data;

namespace Refugio.Infrastructure.Repositories;

public class DogRepository(ShelterDbContext db) : EfSoftDeleteRepository<Dog>(db), IDogRepository
{
    private static IQueryable<Dog> Filter(IQueryable<Dog> query, string? search, DogStatus? status)
    {
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.Name.Contains(search) || d.Breed.Contains(search));
        if (status.HasValue)
            query = query.Where(d => d.Status == status);
        return query;
    }

    public Task<List<Dog>> SearchAsync(string? search, DogStatus? status)
        => Filter(Db.Dogs, search, status).OrderBy(d => d.Name).ToListAsync();

    public Task<Page<Dog>> SearchPagedAsync(string? search, DogStatus? status, int page, int pageSize)
        => Filter(Db.Dogs, search, status).OrderBy(d => d.Name).ToPageAsync(page, pageSize);

    public Task<Dog?> GetWithMedicalHistoryAsync(int id)
        => Db.Dogs
            .Include(d => d.MedicalRecords)
            .Include(d => d.Medications)
            .FirstOrDefaultAsync(d => d.Id == id);

    public Task<bool> IsLiveAsync(int dogId) => Db.Dogs.AnyAsync(d => d.Id == dogId);

    public async Task<List<string>> GetPhotoUrlsAsync(int dogId)
    {
        var dogPhotos = await Db.DogPhotos.IgnoreQueryFilters().Where(p => p.DogId == dogId).Select(p => p.Url).ToListAsync();
        var defaultPhoto = await Db.Dogs.IgnoreQueryFilters().Where(d => d.Id == dogId && d.PhotoUrl != null).Select(d => d.PhotoUrl!).ToListAsync();
        return dogPhotos.Concat(defaultPhoto).Distinct().ToList();
    }

    public override Task<Dog?> GetDeletedByIdAsync(int id)
        => DeletedQuery()
            .Include(d => d.MedicalRecords)
            .Include(d => d.Medications)
            .FirstOrDefaultAsync(d => d.Id == id);

    // --- Photos ---

    public Task<List<DogPhoto>> GetPhotosAsync(int dogId)
        => Db.DogPhotos
            .Where(p => p.DogId == dogId)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.UploadedAt)
            .ToListAsync();

    public Task<Dog?> GetWithPhotosAsync(int dogId)
        => Db.Dogs.Include(d => d.Photos).FirstOrDefaultAsync(d => d.Id == dogId);

    public Task<Dog?> GetWithPhotoAsync(int photoId)
        => Db.Dogs.Include(d => d.Photos).FirstOrDefaultAsync(d => d.Photos.Any(p => p.Id == photoId));

    public void RemovePhotoPermanently(DogPhoto photo) => Db.HardDelete(photo);
}
