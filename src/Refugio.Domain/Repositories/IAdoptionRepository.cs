using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Domain.Repositories;

public interface IAdoptionRepository : ISoftDeleteRepository<Adoption>
{
    /// <summary>All adoptions (optionally by status), newest first, dog included.</summary>
    Task<List<Adoption>> GetAllAsync(AdoptionStatus? status = null);
    Task<Page<Adoption>> GetPagedAsync(AdoptionStatus? status, int page, int pageSize);
    /// <summary>Single adoption with its dog and photos, untracked (read view).</summary>
    Task<Adoption?> GetWithDogAsync(int id);

    /// <summary>Whether the dog has a live adoption of any status.</summary>
    Task<bool> AnyForDogAsync(int dogId);

}
