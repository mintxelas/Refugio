using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Donation-area actor messages.
public sealed record GetDonations;
public sealed record GetDonationsPaged(int Page, int PageSize);
public sealed record GetDonation(int Id);
public sealed record DeleteDonation(int Id);
public sealed record RestoreDonation(int Id);
public sealed record PurgeDonation(int Id);
public sealed record GetDeletedDonations;
public sealed record GetDeletedDonation(int Id);

public sealed record RecordDonation(string DonorName, decimal Amount, DonationCategory Category, string? Notes, string? TaxId, DateTime? Date)
{
    public static RecordDonation From(CreateDonationRequest r) => new(r.DonorName, r.Amount, r.Category, r.Notes, r.TaxId, r.Date);
    public CreateDonationRequest ToRequest() => new(DonorName, Amount, Category, Notes, TaxId, Date);
}

public sealed record UpdateDonation(int Id, string DonorName, decimal Amount, DonationCategory Category, string? Notes, string? TaxId, DateTime? Date)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateDonation From(int id, UpdateDonationRequest r) => new(id, r.DonorName, r.Amount, r.Category, r.Notes, r.TaxId, r.Date);
    public UpdateDonationRequest ToRequest() => new(Id, DonorName, Amount, Category, Notes, TaxId, Date);
}