namespace FlixFind.Api.Tags;

/// <summary>A tag as clients see it. The LLM-only description is deliberately left out.</summary>
/// <param name="Slug">Stable code such as "mind_bending". Key translations and saved choices on this.</param>
/// <param name="Category">Slug of the group the tag belongs to, such as "emotional_register" or "settings".</param>
/// <param name="Label">English display name; clients may translate the slug instead.</param>
public sealed record TagDto(string Slug, string Category, string Label);
