namespace Refugio.Domain.Common;

/// <summary>
/// Generic paged result used by repositories and the API alike. It lives in Domain.Common
/// because the repository contracts (IDogRepository.SearchPagedAsync and friends) return it;
/// moving it to Application would invert the dependency. Paging is a query concern, not a
/// domain rule — it carries no invariants, which is why it is a plain record.
/// </summary>
public record Page<T>(List<T> Items, int TotalCount, int PageNumber, int PageSize);