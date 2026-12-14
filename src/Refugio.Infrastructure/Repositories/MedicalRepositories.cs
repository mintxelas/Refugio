using Microsoft.EntityFrameworkCore;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;
using Refugio.Infrastructure.Data;

namespace Refugio.Infrastructure.Repositories;

public class MedicalRecordRepository(ShelterDbContext db) : EfSoftDeleteRepository<MedicalRecord>(db), IMedicalRecordRepository
{
    public Task<List<MedicalRecord>> GetForDogAsync(int dogId)
        => Db.MedicalRecords.Where(r => r.DogId == dogId).OrderByDescending(r => r.VisitDate).ToListAsync();

    public Task<bool> AnyForDogAsync(int dogId) => Db.MedicalRecords.AnyAsync(r => r.DogId == dogId);

    public override Task<List<MedicalRecord>> GetDeletedAsync()
        => DeletedQuery().Include(r => r.Dog).OrderByDescending(r => r.DeletedAt).ToListAsync();

    public override Task<MedicalRecord?> GetDeletedByIdAsync(int id)
        => DeletedQuery().Include(r => r.Dog).FirstOrDefaultAsync(r => r.Id == id);
}

public class MedicationRepository(ShelterDbContext db) : EfSoftDeleteRepository<Medication>(db), IMedicationRepository
{
    public Task<List<Medication>> GetForDogAsync(int dogId)
        => Db.Medications.Where(m => m.DogId == dogId).OrderByDescending(m => m.StartDate).ToListAsync();

    public Task<bool> AnyForDogAsync(int dogId) => Db.Medications.AnyAsync(m => m.DogId == dogId);

    public override Task<List<Medication>> GetDeletedAsync()
        => DeletedQuery().Include(m => m.Dog).OrderByDescending(m => m.DeletedAt).ToListAsync();

    public override Task<Medication?> GetDeletedByIdAsync(int id)
        => DeletedQuery().Include(m => m.Dog).FirstOrDefaultAsync(m => m.Id == id);
}