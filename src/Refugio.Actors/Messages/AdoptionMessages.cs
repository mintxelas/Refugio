using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Actors.Messages;

// Adoption-area actor messages. Fee and date fields travel as the domain's AdoptionFees group.
public sealed record GetAdoptions(AdoptionStatus? Status);
public sealed record GetAdoptionsPaged(AdoptionStatus? Status, int Page, int PageSize);
public sealed record GetAdoption(int Id);
public sealed record AdvanceAdoption(int Id);
public sealed record DeleteAdoption(int Id);
public sealed record RestoreAdoption(int Id);
public sealed record PurgeAdoption(int Id);
public sealed record GetDeletedAdoptions;
public sealed record GetDeletedAdoption(int Id);
public sealed record ChangeAdoptionStatus(int Id, AdoptionStatus NewStatus, string? Notes)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static ChangeAdoptionStatus From(int id, UpdateAdoptionStatusRequest r) => new(id, r.NewStatus, r.Notes);
    public UpdateAdoptionStatusRequest ToRequest() => new(Id, NewStatus, Notes);
}

public sealed record SubmitAdoption(
    int DogId, string ApplicantName, string? ApplicantEmail, string? ApplicantPhone,
    AdoptionType Type, string? Notes, AdoptionFees Fees)
{
    public static SubmitAdoption From(CreateAdoptionRequest r) => new(
        r.DogId, r.ApplicantName, r.ApplicantEmail, r.ApplicantPhone, r.Type, r.Notes,
        new AdoptionFees(r.PreAdoptionDate, r.AdoptionDate, r.PreAdoptionFeeCharged, r.AdoptionFeeCharged,
            r.PreAdoptionFeePaymentMethod, r.AdoptionFeePaymentMethod));

    public CreateAdoptionRequest ToRequest() => new(
        DogId, ApplicantName, ApplicantEmail, ApplicantPhone, Type, Notes,
        Fees.PreAdoptionDate, Fees.AdoptionDate, Fees.PreAdoptionFeeCharged, Fees.AdoptionFeeCharged,
        Fees.PreAdoptionFeePaymentMethod, Fees.AdoptionFeePaymentMethod);
}

public sealed record UpdateAdoption(
    int Id, string ApplicantName, string? ApplicantEmail, string? ApplicantPhone,
    AdoptionType Type, AdoptionStatus Status, string? Notes, AdoptionFees Fees)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateAdoption From(int id, UpdateAdoptionRequest r) => new(
        id, r.ApplicantName, r.ApplicantEmail, r.ApplicantPhone, r.Type, r.Status, r.Notes,
        new AdoptionFees(r.PreAdoptionDate, r.AdoptionDate, r.PreAdoptionFeeCharged, r.AdoptionFeeCharged,
            r.PreAdoptionFeePaymentMethod, r.AdoptionFeePaymentMethod));

    public UpdateAdoptionRequest ToRequest() => new(
        Id, ApplicantName, ApplicantEmail, ApplicantPhone, Type, Status, Notes,
        Fees.PreAdoptionDate, Fees.AdoptionDate, Fees.PreAdoptionFeeCharged, Fees.AdoptionFeeCharged,
        Fees.PreAdoptionFeePaymentMethod, Fees.AdoptionFeePaymentMethod);
}