using Refugio.Domain.Common;
using Refugio.Domain.Events;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for an adoption or foster application moving through the pipeline.
/// Status changes via <see cref="ChangeStatus"/> raise <see cref="AdoptionStatusChanged"/>
/// (which notifies the applicant by email); <see cref="UpdateDetails"/> edits silently.
/// </summary>
public class Adoption : Entity, IAggregateRoot
{
    public int DogId { get; private set; }
    public Dog Dog { get; private set; } = null!;
    public ICollection<AdoptionPhoto> Photos { get; } = [];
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
        AdoptionType type, string? notes,
        AdoptionStatus status = AdoptionStatus.Applied, DateTime? createdAt = null,
        DateTime? preAdoptionDate = null, DateTime? adoptionDate = null,
        bool preAdoptionFeeCharged = false, bool adoptionFeeCharged = false,
        FeePaymentMethod? preAdoptionFeePaymentMethod = null, FeePaymentMethod? adoptionFeePaymentMethod = null)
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
            CreatedAt = created,
            PreAdoptionDate = preAdoptionDate,
            AdoptionDate = adoptionDate,
            PreAdoptionFeeCharged = preAdoptionFeeCharged,
            AdoptionFeeCharged = adoptionFeeCharged,
            PreAdoptionFeePaymentMethod = preAdoptionFeePaymentMethod,
            AdoptionFeePaymentMethod = adoptionFeePaymentMethod
        };
        adoption.MoveTo(status, created);
        return adoption;
    }

    public void UpdateDetails(
        string applicantName, string? applicantEmail, string? applicantPhone,
        AdoptionType type, AdoptionStatus status, string? notes,
        DateTime? preAdoptionDate = null, DateTime? adoptionDate = null,
        bool preAdoptionFeeCharged = false, bool adoptionFeeCharged = false,
        FeePaymentMethod? preAdoptionFeePaymentMethod = null, FeePaymentMethod? adoptionFeePaymentMethod = null)
    {
        MoveTo(status, DateTime.UtcNow);
        ApplicantName = applicantName;
        ApplicantEmail = applicantEmail;
        ApplicantPhone = applicantPhone;
        Type = type;
        Notes = notes;
        PreAdoptionDate = preAdoptionDate;
        AdoptionDate = adoptionDate;
        PreAdoptionFeeCharged = preAdoptionFeeCharged;
        AdoptionFeeCharged = adoptionFeeCharged;
        PreAdoptionFeePaymentMethod = preAdoptionFeePaymentMethod;
        AdoptionFeePaymentMethod = adoptionFeePaymentMethod;
        UpdatedAt = DateTime.UtcNow;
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
