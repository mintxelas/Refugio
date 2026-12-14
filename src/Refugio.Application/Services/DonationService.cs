using Refugio.Application.Commands;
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
    Task<DonationDto> RecordDonationAsync(RecordDonation command);
    Task<DonationDto?> UpdateDonationAsync(UpdateDonation command);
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

    public async Task<DonationDto> RecordDonationAsync(RecordDonation command)
    {
        var donation = Donation.Record(command.DonorName, command.Amount, command.Category, command.Notes, command.Date, command.TaxId);
        donations.Add(donation);
        await UnitOfWork.SaveChangesAsync();
        return donation.ToDto();
    }

    public async Task<DonationDto?> UpdateDonationAsync(UpdateDonation command)
    {
        var donation = await donations.GetAsync(command.Id);
        if (donation is null) return null;
        donation.Update(command.DonorName, command.Amount, command.Category, command.Notes, command.Date, command.TaxId);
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