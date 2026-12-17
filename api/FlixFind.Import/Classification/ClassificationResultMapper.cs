using System.Text.Json;
using FlixFind.Ai.Classification;

namespace FlixFind.Import.Classification;

/// <summary>
/// Turns the model's JSON into a <see cref="ClassifiedTitle"/>, checked against the vocabulary. Lenient about
/// everything except <c>format</c>: <c>title.format_id IS NOT NULL</c> marks a title as classified, so a title
/// without a usable format must fail and stay eligible for another try. Never touches the database.
/// </summary>
public sealed class ClassificationResultMapper(ILogger<ClassificationResultMapper> logger)
{
    public const int MaxPeople = 5;
    public const int MinOverviewWords = 80;
    public const int MaxOverviewWords = 120;
    public const int MaxTaglineWords = 14;

    public ClassificationOutcome Map(string json, ClassificationVocabulary vocab, long titleId)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return Fail(titleId, $"The answer is not valid JSON: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return Fail(titleId, "The answer is not a JSON object.");

            var issues = new List<string>();

            var format = ReadSingleChoice(root, vocab, ClassificationFields.Format, issues);
            if (format is null)
                return Fail(titleId, "Missing or unknown format.");

            // A missing or unrecognised knowledge value is treated as the least trusting one.
            var knowledge = ReadString(root, ClassificationFields.Knowledge)?.Trim().ToLowerInvariant();
            if (knowledge is null || !ClassificationFields.KnowledgeValues.All.Contains(knowledge))
            {
                issues.Add($"knowledge: unknown value '{knowledge}', treated as overview_only");
                knowledge = ClassificationFields.KnowledgeValues.OverviewOnly;
            }

            var overviewOnly = knowledge == ClassificationFields.KnowledgeValues.OverviewOnly;

            var ending = overviewOnly ? null : ReadSingleChoice(root, vocab, ClassificationFields.Ending, issues);
            var genres = ReadLinks(root, ClassificationFields.CentralGenres, ClassificationFields.OtherGenres, vocab.FindGenre, null, issues);
            var tags = ReadLinks(root, ClassificationFields.CentralTags, ClassificationFields.OtherTags, vocab.FindTag,
                overviewOnly ? vocab.SpoilerTagIds : null, issues);

            var people = ReadStrings(root, ClassificationFields.People);
            if (people.Length > MaxPeople)
                issues.Add($"people: {people.Length} entries, more than {MaxPeople}");

            var overview = ReadString(root, ClassificationFields.Overview)?.Trim();
            if (string.IsNullOrEmpty(overview))
            {
                overview = null;
            }
            else
            {
                var words = overview.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
                if (words is < MinOverviewWords or > MaxOverviewWords)
                    issues.Add($"overview: {words} words, outside {MinOverviewWords}-{MaxOverviewWords}");
            }

            var tagline = ReadString(root, ClassificationFields.Tagline)?.ReplaceLineEndings(" ").Trim();
            if (string.IsNullOrEmpty(tagline))
            {
                tagline = null;
            }
            else
            {
                var words = tagline.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
                if (words > MaxTaglineWords)
                    issues.Add($"tagline: {words} words, more than {MaxTaglineWords}");
            }

            var audit = ReadWarnings(root, vocab, issues);
            List<short> present = overviewOnly
                ? []
                : audit.Where(a => a.Status == ClassificationFields.WarningStatuses.Present)
                    .Select(a => vocab.FindWarning(a.Slug)!.Value).ToList();

            var audience = ReadSingleChoice(root, vocab, ClassificationFields.Audience, issues);
            var basedOn = ReadSingleChoice(root, vocab, ClassificationFields.BasedOn, issues);
            var protagonistAge = ReadSingleChoice(root, vocab, ClassificationFields.ProtagonistAge, issues);
            var timePeriod = ReadSingleChoice(root, vocab, ClassificationFields.TimePeriod, issues);

            foreach (var issue in issues)
                logger.LogWarning("Classification of title {TitleId}: {Issue}", titleId, issue);

            return ClassificationOutcome.Success(new ClassifiedTitle
            {
                FormatId = format.Value,
                AudienceId = audience,
                BasedOnId = basedOn,
                ProtagonistAgeId = protagonistAge,
                EndingId = ending,
                TimePeriodId = timePeriod,
                Overview = overview,
                Tagline = tagline,
                StoryElements = ReadStrings(root, ClassificationFields.StoryElements),
                People = people,
                Events = ReadStrings(root, ClassificationFields.Events),
                Places = ReadStrings(root, ClassificationFields.Places),
                Subjects = ReadStrings(root, ClassificationFields.Subjects),
                Genres = genres,
                Tags = tags,
                PresentWarningIds = present,
                WarningAudit = audit,
                Knowledge = knowledge,
                Uncertain = ReadStrings(root, ClassificationFields.Uncertain),
                MissingVocabulary = ReadStrings(root, ClassificationFields.MissingVocabulary),
                Issues = issues,
            });
        }
    }

    /// <summary>The answer of the warning check. Reads only the requested warnings; a "present" counts only with a scene and a real source.</summary>
    public WarningCheckOutcome MapWarnings(string json, ClassificationVocabulary vocab, IReadOnlyCollection<string> requested, long titleId)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            logger.LogWarning("Warning check of title {TitleId} failed: {Reason}", titleId, ex.Message);
            return WarningCheckOutcome.Failure($"The answer is not valid JSON: {ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(ClassificationFields.ContentWarnings, out _))
            {
                logger.LogWarning("Warning check of title {TitleId} failed: no content_warnings", titleId);
                return WarningCheckOutcome.Failure("The answer has no content_warnings object.");
            }

            var issues = new List<string>();
            var asked = requested.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var audit = new List<WarningAudit>();
            var found = new List<short>();

            foreach (var a in ReadWarnings(root, vocab, issues).Where(a => asked.Contains(a.Slug)))
            {
                var entry = a;
                if (a.Status == ClassificationFields.WarningStatuses.Present
                    && (string.IsNullOrWhiteSpace(a.Note)
                        || string.IsNullOrWhiteSpace(a.Source)
                        || a.Source.Contains(OwnKnowledge, StringComparison.OrdinalIgnoreCase)))
                {
                    issues.Add($"content_warnings.{a.Slug}: present without a scene or a source, treated as unknown");
                    entry = a with { Status = ClassificationFields.WarningStatuses.Unknown };
                }

                audit.Add(entry);
                if (entry.Status == ClassificationFields.WarningStatuses.Present)
                    found.Add(vocab.FindWarning(entry.Slug)!.Value);
            }

            foreach (var issue in issues)
                logger.LogWarning("Warning check of title {TitleId}: {Issue}", titleId, issue);

            return WarningCheckOutcome.Success(new WarningCheck(audit, found, issues));
        }
    }

    private const string OwnKnowledge = "own knowledge";

    private ClassificationOutcome Fail(long titleId, string reason)
    {
        logger.LogWarning("Classification of title {TitleId} failed: {Reason}", titleId, reason);
        return ClassificationOutcome.Failure(reason);
    }

    private static short? ReadSingleChoice(JsonElement root, ClassificationVocabulary vocab, string field, List<string> issues)
    {
        var slug = ReadString(root, field);
        var id = vocab.FindSingleChoice(field, slug);
        // Reported once per call site; format is reported by the caller as a failure.
        if (id is null && field != ClassificationFields.Format && !issues.Contains($"{field}: unknown slug '{slug}'"))
            issues.Add($"{field}: unknown slug '{slug}'");
        return id;
    }

    /// <summary>Central entries win over "other" ones; unknown slugs and repeats are dropped.</summary>
    private static List<ClassifiedLink> ReadLinks(
        JsonElement root, string centralField, string otherField, Func<string?, short?> find,
        IReadOnlySet<short>? excluded, List<string> issues)
    {
        var links = new List<ClassifiedLink>();
        var seen = new HashSet<short>();

        foreach (var (field, isCentral) in new[] { (centralField, true), (otherField, false) })
        {
            foreach (var slug in ReadStrings(root, field))
            {
                var id = find(slug);
                if (id is null)
                {
                    issues.Add($"{field}: unknown slug '{slug}' dropped");
                    continue;
                }

                if (excluded?.Contains(id.Value) == true)
                {
                    issues.Add($"{field}: spoiler tag '{slug}' dropped (overview only)");
                    continue;
                }

                if (!seen.Add(id.Value))
                {
                    if (!isCentral) issues.Add($"{field}: '{slug}' is also central, kept as central");
                    continue;
                }

                links.Add(new ClassifiedLink(id.Value, isCentral));
            }
        }

        return links;
    }

    /// <summary>One entry per warning in the vocabulary. A missing warning or an unknown status counts as "unknown".</summary>
    private static List<WarningAudit> ReadWarnings(JsonElement root, ClassificationVocabulary vocab, List<string> issues)
    {
        var given = new Dictionary<string, WarningAudit>(StringComparer.OrdinalIgnoreCase);

        if (root.TryGetProperty(ClassificationFields.ContentWarnings, out var cw) && cw.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in cw.EnumerateObject())
            {
                var id = vocab.FindWarning(prop.Name);
                if (id is null)
                {
                    issues.Add($"content_warnings: unknown key '{prop.Name}' dropped");
                    continue;
                }

                var warning = vocab.Warnings.First(w => w.Id == id);
                var status = ReadString(prop.Value, ClassificationFields.Status)?.Trim().ToLowerInvariant();
                if (status is null || !ClassificationFields.WarningStatuses.All.Contains(status))
                {
                    issues.Add($"content_warnings.{warning.Slug}: unknown status '{status}', treated as unknown");
                    status = ClassificationFields.WarningStatuses.Unknown;
                }

                given[warning.Slug] = new WarningAudit(
                    warning.Slug, status,
                    ReadString(prop.Value, ClassificationFields.Note)?.Trim() ?? "",
                    ReadString(prop.Value, ClassificationFields.Source)?.Trim() ?? "");
            }
        }

        return vocab.Warnings
            .Select(w => given.TryGetValue(w.Slug, out var a)
                ? a
                : new WarningAudit(w.Slug, ClassificationFields.WarningStatuses.Unknown, "", ""))
            .ToList();
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string[] ReadStrings(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
            return [];

        return array.EnumerateArray()
            .Where(e => e.ValueKind == JsonValueKind.String)
            .Select(e => e.GetString()!.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
