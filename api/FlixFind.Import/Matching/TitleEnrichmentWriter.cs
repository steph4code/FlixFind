using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Import.Matching;

/// <summary>
/// Saves what TMDB says about who is in titles and where they stream: people, credits and avail.title_provider.
/// Used when a title is first matched and again when the enrich step refreshes it. Saving a title replaces its credits
/// and its availability with what TMDB lists now, and stamps tmdb_enriched_at. Call it inside the caller's transaction.
/// </summary>
public sealed class TitleEnrichmentWriter(TimeProvider time)
{
    /// <param name="enrichment">By title id. Titles must already exist in catalog.title.</param>
    public async Task SaveAsync(FlixFindDbContext db, IReadOnlyDictionary<long, TitleEnrichment> enrichment, CancellationToken ct)
    {
        if (enrichment.Count == 0) return;

        await SavePeopleAndCreditsAsync(db, enrichment, ct);
        await SaveProvidersAsync(db, enrichment, ct);

        var ids = enrichment.Keys.ToArray();
        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlAsync(
            $"UPDATE catalog.title SET tmdb_enriched_at = {now} WHERE title_id = ANY({ids})", ct);
    }

    private static async Task SavePeopleAndCreditsAsync(
        FlixFindDbContext db, IReadOnlyDictionary<long, TitleEnrichment> enrichment, CancellationToken ct)
    {
        var titleIds = enrichment.Keys.ToArray();
        // A refreshed title keeps only the credits TMDB lists now.
        await db.Database.ExecuteSqlAsync($"DELETE FROM catalog.title_credit WHERE title_id = ANY({titleIds})", ct);

        var credits = enrichment.SelectMany(e => e.Value.Credits.Select(c => (TitleId: e.Key, Credit: c))).ToList();
        if (credits.Count == 0) return;

        // One row per person, or the upsert would touch the same row twice.
        var people = credits.Select(c => c.Credit).GroupBy(c => c.TmdbPersonId).Select(g => g.First()).ToList();
        var tmdbIds = people.Select(p => p.TmdbPersonId).ToArray();
        var names = people.Select(p => p.Name).ToArray();
        var departments = people.Select(p => p.KnownForDepartment).ToArray();
        var profiles = people.Select(p => p.ProfilePath).ToArray();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO catalog.person (tmdb_person_id, name, known_for_department, profile_path)
            SELECT u.id, u.name, u.department, u.profile
            FROM unnest({tmdbIds}::int[], {names}::text[], {departments}::text[], {profiles}::text[]) AS u(id, name, department, profile)
            ON CONFLICT (tmdb_person_id) DO UPDATE
              SET name = EXCLUDED.name,
                  known_for_department = COALESCE(EXCLUDED.known_for_department, catalog.person.known_for_department),
                  profile_path = COALESCE(EXCLUDED.profile_path, catalog.person.profile_path)
            """, ct);

        var personIds = (await db.People.AsNoTracking()
                .Where(p => tmdbIds.Contains(p.TmdbPersonId))
                .Select(p => new { p.TmdbPersonId, p.PersonId })
                .ToListAsync(ct))
            .ToDictionary(p => p.TmdbPersonId, p => p.PersonId);

        var rows = credits.Where(c => personIds.ContainsKey(c.Credit.TmdbPersonId)).ToList();
        var creditTitles = rows.Select(c => c.TitleId).ToArray();
        var creditPeople = rows.Select(c => personIds[c.Credit.TmdbPersonId]).ToArray();
        var roles = rows.Select(c => c.Credit.Role).ToArray();
        var characters = rows.Select(c => c.Credit.Character).ToArray();
        var orders = rows.Select(c => c.Credit.BillingOrder is { } o ? (int?)o : null).ToArray();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO catalog.title_credit (title_id, person_id, role, character, billing_order)
            SELECT u.title_id, u.person_id, u.role, u.character, u.billing_order::smallint
            FROM unnest({creditTitles}::bigint[], {creditPeople}::bigint[], {roles}::text[], {characters}::text[], {orders}::int[])
              AS u(title_id, person_id, role, character, billing_order)
            ON CONFLICT DO NOTHING
            """, ct);
    }

    private async Task SaveProvidersAsync(
        FlixFindDbContext db, IReadOnlyDictionary<long, TitleEnrichment> enrichment, CancellationToken ct)
    {
        var services = await db.StreamingServices.AsNoTracking()
            .Select(s => new { s.ServiceId, s.TmdbProviderIds, s.AccessModel })
            .ToListAsync(ct);
        var countries = (await db.Countries.AsNoTracking().Select(c => c.Code).ToListAsync(ct)).Select(c => c.Trim()).ToHashSet();

        // A paid-per-title service (Fandango at Home) counts only when rented or bought; every other service only when streamed.
        var serviceFor = new Dictionary<(int ProviderId, ProviderOffer Offer), short>();
        foreach (var s in services)
        {
            var offer = s.AccessModel == FlixFind.Data.Entities.AccessModel.RentOrBuy ? ProviderOffer.RentOrBuy : ProviderOffer.Stream;
            foreach (var providerId in s.TmdbProviderIds) serviceFor[(providerId, offer)] = s.ServiceId;
        }

        var rows = enrichment
            .SelectMany(e => e.Value.Providers
                .Where(p => countries.Contains(p.Country) && serviceFor.ContainsKey((p.ProviderId, p.Offer)))
                .Select(p => (TitleId: e.Key, p.Country, ServiceId: serviceFor[(p.ProviderId, p.Offer)])))
            .Distinct()
            .ToList();

        var titleIds = rows.Select(r => r.TitleId).ToArray();
        var rowCountries = rows.Select(r => r.Country).ToArray();
        var serviceIds = rows.Select(r => (int)r.ServiceId).ToArray();
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var allTitleIds = enrichment.Keys.ToArray();

        // Rows TMDB no longer lists go; rows it still lists keep the day they were first seen.
        await db.Database.ExecuteSqlAsync($"""
            DELETE FROM avail.title_provider p
            WHERE p.title_id = ANY({allTitleIds})
              AND NOT EXISTS (
                SELECT 1 FROM unnest({titleIds}::bigint[], {rowCountries}::text[], {serviceIds}::int[]) AS u(title_id, country, service_id)
                WHERE u.title_id = p.title_id AND u.country = p.country AND u.service_id = p.service_id)
            """, ct);
        if (rows.Count == 0) return;
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO avail.title_provider (title_id, country, service_id, first_seen)
            SELECT u.title_id, u.country, u.service_id::smallint, {today}
            FROM unnest({titleIds}::bigint[], {rowCountries}::text[], {serviceIds}::int[]) AS u(title_id, country, service_id)
            ON CONFLICT DO NOTHING
            """, ct);
    }
}
