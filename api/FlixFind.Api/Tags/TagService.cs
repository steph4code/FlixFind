using FlixFind.Api.Common;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tags;

/// <summary>Reads the tag list. Knows nothing about HTTP; endpoints turn its results into responses.</summary>
public sealed class TagService(FlixFindDbContext db)
{
    /// <summary>Active tags in display order, optionally limited to one type (any case). An unknown type is a validation error.</summary>
    public async Task<ServiceResult<TagDto[]>> GetTagsAsync(string? type, CancellationToken ct)
    {
        var query = db.Tags.AsNoTracking().Where(t => t.IsActive);
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!EnumQuery.TryParse<TagType>(type, out var wanted))
                return ServiceResult<TagDto[]>.Invalid("type",
                    $"Unknown tag type '{type}'. Use one of: {string.Join(", ", EnumQuery.Names<TagType>())}.");
            query = query.Where(t => t.TagType == wanted);
        }

        var tags = await query
            .OrderBy(t => t.TagType)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.TagId)
            .Select(t => new TagDto(t.Slug, t.TagType, t.Label))
            .ToArrayAsync(ct);

        return ServiceResult<TagDto[]>.Ok(tags);
    }
}
