using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Import.Classification;

/// <summary>A lookup row as the classifier sees it.</summary>
public sealed record VocabularyEntry(short Id, string Slug, string Description);

public sealed record WarningEntry(short Id, string Slug, string Description, string? DoesNotCount);

public sealed record TagEntry(short Id, string Slug, string Description, string CategorySlug);

public sealed record TagCategoryEntry(string Slug, string Label, string Description);

/// <summary>
/// The active vocabulary the model may pick from, read once per run. The prompt builder renders it and the
/// result mapper validates against it, so both always agree. Every list is in a fixed order (sort order, then id).
/// </summary>
public sealed class ClassificationVocabulary
{
    /// <summary>The tag category whose tags reveal the ending. Dropped when the model only knows the overview.</summary>
    public const string SpoilerCategorySlug = "spoilers";

    private readonly Dictionary<string, Dictionary<string, short>> _singleChoice;
    private readonly Dictionary<string, short> _genres;
    private readonly Dictionary<string, short> _tags;
    private readonly Dictionary<string, short> _warnings;

    public ClassificationVocabulary(
        IReadOnlyDictionary<string, IReadOnlyList<VocabularyEntry>> singleChoice,
        IReadOnlyList<VocabularyEntry> genres,
        IReadOnlyList<WarningEntry> warnings,
        IReadOnlyList<TagCategoryEntry> tagCategories,
        IReadOnlyList<TagEntry> tags)
    {
        foreach (var field in ClassificationFields.SingleChoice)
            if (!singleChoice.ContainsKey(field))
                throw new ArgumentException($"Missing single-choice vocabulary '{field}'.", nameof(singleChoice));

        SingleChoice = singleChoice;
        Genres = genres;
        Warnings = warnings;
        TagCategories = tagCategories;
        Tags = tags;

        _singleChoice = singleChoice.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.ToDictionary(e => e.Slug, e => e.Id, StringComparer.OrdinalIgnoreCase));
        _genres = genres.ToDictionary(e => e.Slug, e => e.Id, StringComparer.OrdinalIgnoreCase);
        _tags = tags.ToDictionary(e => e.Slug, e => e.Id, StringComparer.OrdinalIgnoreCase);
        _warnings = warnings.ToDictionary(e => e.Slug, e => e.Id, StringComparer.OrdinalIgnoreCase);
        SpoilerTagIds = tags.Where(t => t.CategorySlug == SpoilerCategorySlug).Select(t => t.Id).ToHashSet();
    }

    public IReadOnlyDictionary<string, IReadOnlyList<VocabularyEntry>> SingleChoice { get; }
    public IReadOnlyList<VocabularyEntry> Genres { get; }
    public IReadOnlyList<WarningEntry> Warnings { get; }
    public IReadOnlyList<TagCategoryEntry> TagCategories { get; }
    public IReadOnlyList<TagEntry> Tags { get; }
    public IReadOnlySet<short> SpoilerTagIds { get; }

    public short? FindSingleChoice(string field, string? slug) => Find(_singleChoice[field], slug);
    public short? FindGenre(string? slug) => Find(_genres, slug);
    public short? FindTag(string? slug) => Find(_tags, slug);
    public short? FindWarning(string? slug) => Find(_warnings, slug);

    private static short? Find(Dictionary<string, short> map, string? slug) =>
        slug is not null && map.TryGetValue(slug.Trim(), out var id) ? id : null;

    public static async Task<ClassificationVocabulary> LoadAsync(FlixFindDbContext db, CancellationToken ct)
    {
        static async Task<IReadOnlyList<VocabularyEntry>> Load<T>(IQueryable<T> set, CancellationToken ct) where T : LookupEntry =>
            await set.AsNoTracking().Where(e => e.IsActive).OrderBy(e => e.SortOrder).ThenBy(e => e.Id)
                .Select(e => new VocabularyEntry(e.Id, e.Slug, e.Description)).ToListAsync(ct);

        var singleChoice = new Dictionary<string, IReadOnlyList<VocabularyEntry>>
        {
            [ClassificationFields.Format] = await Load(db.Formats, ct),
            [ClassificationFields.Audience] = await Load(db.Audiences, ct),
            [ClassificationFields.BasedOn] = await Load(db.BasedOn, ct),
            [ClassificationFields.ProtagonistAge] = await Load(db.ProtagonistAges, ct),
            [ClassificationFields.Ending] = await Load(db.Endings, ct),
            [ClassificationFields.TimePeriod] = await Load(db.TimePeriods, ct),
        };

        var genres = await Load(db.Genres, ct);

        var warnings = await db.ContentWarnings.AsNoTracking().Where(e => e.IsActive)
            .OrderBy(e => e.SortOrder).ThenBy(e => e.Id)
            .Select(e => new WarningEntry(e.Id, e.Slug, e.Description, e.DoesNotCount)).ToListAsync(ct);

        var categories = await db.TagCategories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync(ct);
        var tagRows = await db.Tags.AsNoTracking().Where(t => t.IsActive).ToListAsync(ct);

        var tags = new List<TagEntry>();
        foreach (var category in categories)
            tags.AddRange(tagRows.Where(t => t.TagCategoryId == category.Id)
                .OrderBy(t => t.SortOrder).ThenBy(t => t.TagId)
                .Select(t => new TagEntry(t.TagId, t.Slug, t.Description, category.Slug)));

        var usedCategories = categories.Where(c => tags.Any(t => t.CategorySlug == c.Slug))
            .Select(c => new TagCategoryEntry(c.Slug, c.Label, c.Description)).ToList();

        return new ClassificationVocabulary(singleChoice, genres, warnings, usedCategories, tags);
    }
}
