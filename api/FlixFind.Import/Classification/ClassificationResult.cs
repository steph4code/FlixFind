namespace FlixFind.Import.Classification;

/// <summary>A genre or tag a title gets, with whether it is central to the title.</summary>
public sealed record ClassifiedLink(short Id, bool IsCentral);

/// <summary>What the model said about one warning. Kept for the audit row; only "present" becomes a title row.</summary>
public sealed record WarningAudit(string Slug, string Status, string Note, string Source);

/// <summary>A validated answer, ready to save. Every id exists in the vocabulary it was checked against.</summary>
public sealed record ClassifiedTitle
{
    public required short FormatId { get; init; }
    public short? AudienceId { get; init; }
    public short? BasedOnId { get; init; }
    public short? ProtagonistAgeId { get; init; }
    public short? EndingId { get; init; }
    public short? TimePeriodId { get; init; }

    /// <summary>Null when the model returned a blank overview, so the caller keeps the TMDB one.</summary>
    public string? Overview { get; init; }

    /// <summary>A short hook for users. Null when the model returned a blank one.</summary>
    public string? Tagline { get; init; }
    public required string[] StoryElements { get; init; }
    public required string[] People { get; init; }
    public required string[] Events { get; init; }
    public required string[] Places { get; init; }
    public required string[] Subjects { get; init; }

    public required IReadOnlyList<ClassifiedLink> Genres { get; init; }
    public required IReadOnlyList<ClassifiedLink> Tags { get; init; }

    /// <summary>Ids of the warnings marked present. These become <c>title_content_warning</c> rows.</summary>
    public required IReadOnlyList<short> PresentWarningIds { get; init; }

    /// <summary>All warnings in vocabulary order, as the model returned them.</summary>
    public required IReadOnlyList<WarningAudit> WarningAudit { get; init; }

    public required string Knowledge { get; init; }
    public required string[] Uncertain { get; init; }
    public required string[] MissingVocabulary { get; init; }

    /// <summary>Things the mapper dropped, fixed or logged, such as unknown slugs. For the audit row.</summary>
    public required IReadOnlyList<string> Issues { get; init; }
}

/// <summary>Either a <see cref="ClassifiedTitle"/> or the reason none could be made.</summary>
public sealed record ClassificationOutcome
{
    public ClassifiedTitle? Title { get; private init; }
    public string? FailureReason { get; private init; }
    public bool Succeeded => Title is not null;

    public static ClassificationOutcome Success(ClassifiedTitle title) => new() { Title = title };
    public static ClassificationOutcome Failure(string reason) => new() { FailureReason = reason };
}

/// <summary>A validated answer from the warning check. Only the warnings that were asked about are in it.</summary>
/// <param name="Audit">One entry per requested warning, as the model answered after the checks below.</param>
/// <param name="FoundIds">Warnings found present, with a named scene and a source other than the model's own knowledge.</param>
/// <param name="Issues">Things the mapper dropped or downgraded, for the audit row.</param>
public sealed record WarningCheck(IReadOnlyList<WarningAudit> Audit, IReadOnlyList<short> FoundIds, IReadOnlyList<string> Issues);

/// <summary>Either a <see cref="WarningCheck"/> or the reason none could be made.</summary>
public sealed record WarningCheckOutcome
{
    public WarningCheck? Check { get; private init; }
    public string? FailureReason { get; private init; }
    public bool Succeeded => Check is not null;

    public static WarningCheckOutcome Success(WarningCheck check) => new() { Check = check };
    public static WarningCheckOutcome Failure(string reason) => new() { FailureReason = reason };
}
