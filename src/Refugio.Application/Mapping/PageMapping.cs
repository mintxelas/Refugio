using Refugio.Domain.Common;

namespace Refugio.Application.Mapping;

/// <summary>Maps a paged entity result to a paged DTO result.</summary>
public static class PageMapping
{
    public static Page<TDto> ToDto<TEntity, TDto>(
        this Page<TEntity> page, Func<TEntity, TDto> map)
        => new(page.Items.Select(map).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
}