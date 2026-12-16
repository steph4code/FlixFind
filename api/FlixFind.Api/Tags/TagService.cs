using FlixFind.Api.Common;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Tags;

/// <summary>Reads the tag list. Knows nothing about HTTP; endpoints turn its results into responses.</summary>
public sealed class TagService(FlixFindDbContext db)
{
    /// <summary>
    /// Active tags in display order (category, then sort order), optionally limited to one category by slug
    /// (any case). An unknown category is a validation error.
    /// </summary>
    public async Task<ServiceResult<TagDto[]>> GetTagsAsync(string? category, CancellationToken ct)
    {
        var tags = db.Tags.AsNoTracking().Where(t => t.IsActive)
            .Join(db.TagCategories.AsNoTracking(), t => t.TagCategoryId, c => c.Id, (t, c) => new { Tag = t, Category = c });

        if (!string.IsNullOrWhiteSpace(category))
        {
            var wanted = category.Trim().ToLowerInvariant();
            if (!await db.TagCategories.AnyAsync(c => c.Slug == wanted, ct))
                return ServiceResult<TagDto[]>.Invalid("category", $"Unknown tag category '{category}'.");
            tags = tags.Where(x => x.Category.Slug == wanted);
        }

        var result = await tags
            .OrderBy(x => x.Category.SortOrder)
            .ThenBy(x => x.Tag.SortOrder)
            .ThenBy(x => x.Tag.TagId)
            .Select(x => new TagDto(x.Tag.Slug, x.Category.Slug, x.Tag.Label))
            .ToArrayAsync(ct);

        return ServiceResult<TagDto[]>.Ok(result);
    }
}
