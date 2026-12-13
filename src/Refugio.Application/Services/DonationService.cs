using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

/// <summary>Use cases for the Donation aggregate.</summary>
public interface IDonationService
{
    Task<List<DonationDto>> GetDonationsAsync();
    Task<Page<DonationDto>> GetDonationsPagedAsync(int page, int pageSize = 25);
    Task<DonationDto?> GetDonationAsync(int id);
    Task<DonationDto> RecordDonationAsync(CreateDonationRequest request);
    Task<DonationDto?> UpdateDonationAsync(UpdateDonationRequest request);
    Task<bool> DeleteDonationAsync(int id);
    Task<bool> RestoreDonationAsync(int id);
    Task<bool> PurgeDonationAsync(int id);
    Task<List<DonationDto>> GetDeletedDonationsAsync();
    Task<DonationDto?> GetDeletedDonationAsync(int id);
}

public class DonationService(IDonationRepository donations, IUnitOfWork unitOfWork)
    : ShelterServiceBase(unitOfWork), IDonationService
{
    public async Task<List<DonationDto>> GetDonationsAsync()
        => (await donations.GetAllAsync()).Select(d => d.ToDto()).ToList();

    public async Task<Page<DonationDto>> GetDonationsPagedAsync(int page, int pageSize = 25)
        => (await donations.GetPagedAsync(page, pageSize)).ToDto(d => d.ToDto());

    public async Task<DonationDto?> GetDonationAsync(int id)
        => (await donations.GetAsync(id))?.ToDto();

    public async Task<DonationDto> RecordDonationAsync(CreateDonationRequest request)
    {
        var donation = Donation.Record(request.DonorName, request.Amount, request.Category, request.Notes, request.Date, request.TaxId);
        donations.Add(donation);
        await UnitOfWork.SaveChangesAsync();
        return donation.ToDto();
    }

    public async Task<DonationDto?> UpdateDonationAsync(UpdateDonationRequest request)
    {
        var donation = await donations.GetAsync(request.Id);
        if (donation is null) return null;
        donation.Update(request.DonorName, request.Amount, request.Category, request.Notes, request.Date, request.TaxId);
        await UnitOfWork.SaveChangesAsync();
        return donation.ToDto();
    }

    public Task<bool> DeleteDonationAsync(int id) => SoftDeleteAsync(() => donations.GetAsync(id), donations.Remove);
    public Task<bool> RestoreDonationAsync(int id) => RestoreAsync(() => donations.GetDeletedByIdAsync(id));
    public Task<bool> PurgeDonationAsync(int id) => PurgeAsync(() => donations.GetDeletedByIdAsync(id), donations.RemovePermanently);

    public async Task<List<DonationDto>> GetDeletedDonationsAsync()
        => (await donations.GetDeletedAsync()).Select(d => d.ToDto()).ToList();

    public async Task<DonationDto?> GetDeletedDonationAsync(int id)
        => (await donations.GetDeletedByIdAsync(id))?.ToDto();
}