namespace Refugio.Domain.Common;

/// <summary>Implemented by the Dependents of a Dog (medical records, medications).</summary>
public interface IHasDogId
{
    int DogId { get; }
}
