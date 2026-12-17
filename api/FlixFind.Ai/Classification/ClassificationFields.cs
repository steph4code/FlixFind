namespace FlixFind.Ai.Classification;

/// <summary>The property names of the model's JSON answer, shared by the schema writer and the result mapper.</summary>
public static class ClassificationFields
{
    public const string Knowledge = "knowledge";
    public const string Format = "format";
    public const string Audience = "audience";
    public const string BasedOn = "based_on";
    public const string ProtagonistAge = "protagonist_age";
    public const string Ending = "ending";
    public const string TimePeriod = "time_period";
    public const string CentralGenres = "central_genres";
    public const string OtherGenres = "other_genres";
    public const string CentralTags = "central_tags";
    public const string OtherTags = "other_tags";
    public const string StoryElements = "story_elements";
    public const string People = "people";
    public const string Events = "events";
    public const string Places = "places";
    public const string Subjects = "subjects";
    public const string Overview = "overview";
    public const string Tagline = "tagline";
    public const string ContentWarnings = "content_warnings";
    public const string Uncertain = "uncertain";
    public const string MissingVocabulary = "missing_vocabulary";

    public const string Status = "status";
    public const string Note = "note";
    public const string Source = "source";

    /// <summary>The six one-value fields, in schema order.</summary>
    public static readonly string[] SingleChoice = [Format, Audience, BasedOn, ProtagonistAge, Ending, TimePeriod];

    public static class KnowledgeValues
    {
        public const string WellKnown = "well_known";
        public const string PartlyKnown = "partly_known";
        public const string OverviewOnly = "overview_only";

        public static readonly string[] All = [WellKnown, PartlyKnown, OverviewOnly];
    }

    public static class WarningStatuses
    {
        public const string Present = "present";
        public const string Absent = "absent";
        public const string Unknown = "unknown";

        public static readonly string[] All = [Present, Absent, Unknown];
    }
}
