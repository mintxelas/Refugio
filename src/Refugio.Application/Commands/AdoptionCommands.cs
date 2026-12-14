using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Commands;

/// <summary>Fee and date fields travel as the domain's AdoptionFees group; null means none charged, no dates.</summary>
public sealed record SubmitAdoption(
    int DogId, string ApplicantName, string? ApplicantEmail, string? ApplicantPhone,
    AdoptionType Type, string? Notes, AdoptionFees? Fees = null)
{
    public static SubmitAdoption From(CreateAdoptionRequest r) => new(
        r.DogId, r.ApplicantName, r.ApplicantEmail, r.ApplicantPhone, r.Type, r.Notes,
        new AdoptionFees(r.PreAdoptionDate, r.AdoptionDate, r.PreAdoptionFeeCharged, r.AdoptionFeeCharged,
            r.PreAdoptionFeePaymentMethod, r.AdoptionFeePaymentMethod));
}

public sealed record UpdateAdoption(
    int Id, string ApplicantName, string? ApplicantEmail, string? ApplicantPhone,
    AdoptionType Type, AdoptionStatus Status, string? Notes, AdoptionFees? Fees = null)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static UpdateAdoption From(int id, UpdateAdoptionRequest r) => new(
        id, r.ApplicantName, r.ApplicantEmail, r.ApplicantPhone, r.Type, r.Status, r.Notes,
        new AdoptionFees(r.PreAdoptionDate, r.AdoptionDate, r.PreAdoptionFeeCharged, r.AdoptionFeeCharged,
            r.PreAdoptionFeePaymentMethod, r.AdoptionFeePaymentMethod));
}

public sealed record ChangeAdoptionStatus(int Id, AdoptionStatus NewStatus, string? Notes)
{
    /// <summary>The route id wins over any id in the body.</summary>
    public static ChangeAdoptionStatus From(int id, UpdateAdoptionStatusRequest r) => new(id, r.NewStatus, r.Notes);
}