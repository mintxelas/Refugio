using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>
/// Aggregate root for one vet visit. It has its own lifecycle (edit, delete, restore, purge)
/// and refers to its dog by id; it may only be added or restored while that dog is live.
/// </summary>
public class MedicalRecord : SoftDeletableEntity, IAggregateRoot
{
    public int DogId { get; private set; }
    public Dog Dog { get; private set; } = null!;
    public DateTime VisitDate { get; private set; } = DateTime.UtcNow;
    public string VetName { get; private set; } = "";
    public string Diagnosis { get; private set; } = "";
    public string Treatment { get; private set; } = "";
    public string? Notes { get; private set; }
    public DateTime? NextVisitDate { get; private set; }

    private MedicalRecord() { }

    public static MedicalRecord Create(
        int dogId, string vetName, string diagnosis, string treatment,
        string? notes, DateTime? nextVisitDate, DateTime? visitDate = null) => new()
    {
        DogId = dogId,
        VetName = vetName,
        Diagnosis = diagnosis,
        Treatment = treatment,
        Notes = notes,
        NextVisitDate = nextVisitDate,
        VisitDate = visitDate ?? DateTime.UtcNow
    };

    public void Update(
        string vetName, string diagnosis, string treatment, string? notes,
        DateTime visitDate, DateTime? nextVisitDate)
    {
        VetName = vetName;
        Diagnosis = diagnosis;
        Treatment = treatment;
        Notes = notes;
        VisitDate = visitDate;
        NextVisitDate = nextVisitDate;
    }
}
