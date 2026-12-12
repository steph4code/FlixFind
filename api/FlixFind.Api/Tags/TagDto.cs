using FlixFind.Data.Entities;

namespace FlixFind.Api.Tags;

/// <summary>A tag as clients see it. The LLM-only description is deliberately left out.</summary>
/// <param name="Slug">Stable code such as "mind-bending". Key translations and saved choices on this.</param>
/// <param name="TagType">What the tag is about, such as "mood" or "contentWarning".</param>
/// <param name="Label">English display name; clients may translate the slug instead.</param>
public sealed record TagDto(string Slug, TagType TagType, string Label);
