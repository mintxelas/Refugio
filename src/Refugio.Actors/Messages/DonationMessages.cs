namespace Refugio.Actors.Messages;

// Donation-area actor messages. Record/Update are application commands.
public sealed record GetDonations;
public sealed record GetDonationsPaged(int Page, int PageSize);
public sealed record GetDonation(int Id);
public sealed record DeleteDonation(int Id);
public sealed record RestoreDonation(int Id);
public sealed record PurgeDonation(int Id);
public sealed record GetDeletedDonations;
public sealed record GetDeletedDonation(int Id);