using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>Part of the Dog aggregate: one gallery image. The Dog keeps at most one of them as the Default photo.</summary>
public class DogPhoto : SoftDeletableEntity
{
    public int DogId { get; private set; }
    public Dog? Dog { get; private set; }
    public string Url { get; private set; } = "";
    public bool IsDefault { get; private set; }
    public DateTime UploadedAt { get; private set; } = DateTime.UtcNow;

    private DogPhoto() { }

    public static DogPhoto Create(int dogId, string url, bool isDefault = false, DateTime? uploadedAt = null) => new()
    {
        DogId = dogId,
        Url = url,
        IsDefault = isDefault,
        UploadedAt = uploadedAt ?? DateTime.UtcNow
    };

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
}
