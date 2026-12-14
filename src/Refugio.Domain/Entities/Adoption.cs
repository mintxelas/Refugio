using Refugio.Domain.Common;
using Refugio.Domain.Events;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for an adoption or foster application moving through the pipeline.
/// Any status change — via <see cref="ChangeStatus"/> or <see cref="UpdateDetails"/> — raises
/// <see cref="AdoptionStatusChanged"/> (which notifies the applicant by email).
/// </summary>
public class Adoption : SoftDeletableEntity, IAggregateRoot
{
    public int DogId { get; private set; }
    public Dog Dog { get; private set; } = null!;
    public string ApplicantName { get; private set; } = "";
    public string? ApplicantEmail { get; private set; }
    public string? ApplicantPhone { get; private set; }
    public AdoptionType Type { get; private set; } = AdoptionType.Adoption;
    public AdoptionStatus Status { get; private set; } = AdoptionStatus.Applied;
    public string? Notes { get; private set; }
    public DateTime? PreAdoptionDate { get; private set; }
    public DateTime? AdoptionDate { get; private set; }
    public bool PreAdoptionFeeCharged { get; private set; }
    public bool AdoptionFeeCharged { get; private set; }
    public FeePaymentMethod? PreAdoptionFeePaymentMethod { get; private set; }
    public FeePaymentMethod? AdoptionFeePaymentMethod { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    /// <summary>When the adoption entered Finalized. Set once; the reports use it.</summary>
    public DateTime? FinalizedAt { get; private set; }

    private Adoption() { }

    public static Adoption Submit(
        int dogId, string applicantName, string? applicantEmail, string? applicantPhone,
        AdoptionType type, string? notes, AdoptionFees? fees = null,
        AdoptionStatus status = AdoptionStatus.Applied, DateTime? createdAt = null)
    {
        var created = createdAt ?? DateTime.UtcNow;
        var adoption = new Adoption
        {
            DogId = dogId,
            ApplicantName = applicantName,
            ApplicantEmail = applicantEmail,
            ApplicantPhone = applicantPhone,
            Type = type,
            Notes = notes,
            CreatedAt = created
        };
        adoption.ApplyFees(fees);
        adoption.MoveTo(status, created);
        return adoption;
    }

    public void UpdateDetails(
        string applicantName, string? applicantEmail, string? applicantPhone,
        AdoptionType type, AdoptionStatus status, string? notes, AdoptionFees? fees)
    {
        var previous = Status;
        MoveTo(status, DateTime.UtcNow);
        ApplicantName = applicantName;
        ApplicantEmail = applicantEmail;
        ApplicantPhone = applicantPhone;
        Type = type;
        Notes = notes;
        ApplyFees(fees);
        UpdatedAt = DateTime.UtcNow;
        if (status != previous)
            Raise(new AdoptionStatusChanged(Id, ApplicantName, ApplicantEmail, status));
    }

    private void ApplyFees(AdoptionFees? fees)
    {
        PreAdoptionDate = fees?.PreAdoptionDate;
        AdoptionDate = fees?.AdoptionDate;
        PreAdoptionFeeCharged = fees?.PreAdoptionFeeCharged ?? false;
        AdoptionFeeCharged = fees?.AdoptionFeeCharged ?? false;
        PreAdoptionFeePaymentMethod = fees?.PreAdoptionFeePaymentMethod;
        AdoptionFeePaymentMethod = fees?.AdoptionFeePaymentMethod;
    }

    public void ChangeStatus(AdoptionStatus newStatus, string? notes = null)
    {
        if (newStatus == Status) return;
        MoveTo(newStatus, DateTime.UtcNow);
        UpdatedAt = DateTime.UtcNow;
        if (notes is not null) Notes = notes;
        Raise(new AdoptionStatusChanged(Id, ApplicantName, ApplicantEmail, newStatus));
    }

    /// <summary>A Finalized or Rejected adoption never leaves its status.</summary>
    private void EnsureCanMoveTo(AdoptionStatus newStatus)
    {
        if (IsTerminal(Status) && newStatus != Status)
            throw new DomainRuleViolation($"Adoption {Id} is already {Status} and cannot move to {newStatus}.");
    }

    /// <summary>The one way to change status: guards the terminal states and stamps the finalization.</summary>
    private void MoveTo(AdoptionStatus newStatus, DateTime at)
    {
        EnsureCanMoveTo(newStatus);
        if (newStatus == AdoptionStatus.Finalized && Status != AdoptionStatus.Finalized) FinalizedAt = at;
        Status = newStatus;
    }

    private static bool IsTerminal(AdoptionStatus status) =>
        status is AdoptionStatus.Finalized or AdoptionStatus.Rejected;

    /// <summary>The next step in the pipeline, or the current status when terminal.</summary>
    public AdoptionStatus NextStatus() => Status switch
    {
        AdoptionStatus.Applied   => AdoptionStatus.Interview,
        AdoptionStatus.Interview => AdoptionStatus.HomeCheck,
        AdoptionStatus.HomeCheck => AdoptionStatus.Approved,
        AdoptionStatus.Approved  => AdoptionStatus.Finalized,
        _                        => Status
    };
}

/// <summary>
/// The fee and date fields of an adoption. They always travel together (submit, edit, DTO),
/// so they travel together as one parameter group instead of six loose arguments.
/// </summary>
public sealed record AdoptionFees(
    DateTime? PreAdoptionDate = null,
    DateTime? AdoptionDate = null,
    bool PreAdoptionFeeCharged = false,
    bool AdoptionFeeCharged = false,
    FeePaymentMethod? PreAdoptionFeePaymentMethod = null,
    FeePaymentMethod? AdoptionFeePaymentMethod = null);

public enum AdoptionType { Adoption, Foster }

public enum AdoptionStatus
{
    Applied,
    Interview,
    HomeCheck,
    Approved,
    Finalized,
    Rejected
}

public enum FeePaymentMethod { Cash, Bizum, Transfer }
