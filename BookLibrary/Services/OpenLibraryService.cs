using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using BookLibrary.Models;

namespace BookLibrary.Services
{
    /// <summary>
    /// All communication with the OpenLibrary REST API.
    /// Returns pure domain models — no ViewModels or UI types.
    /// </summary>
    public class OpenLibraryService
    {
        private readonly HttpClient _http;

        public OpenLibraryService(HttpClient http)
        {
            _http = http;
        }

        // ─── Search ───────────────────────────────────────────────────────────

        /// <summary>Searches OpenLibrary for <paramref name="query"/>, returns up to 12 results.</summary>
        public async Task<List<SearchResult>> SearchAsync(string query, int limit = 12)
        {
            string encoded = Uri.EscapeDataString(query);
            string url = $"https://openlibrary.org/search.json?q={encoded}&limit=15" +
                         "&fields=key,title,author_name,first_publish_year,cover_i,isbn,subject";

            var response = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(response);

            var results = new List<SearchResult>();
            foreach (var el in doc.RootElement.GetProperty("docs").EnumerateArray())
            {
                if (results.Count >= limit) break;
                var result = ParseSearchResult(el);
                if (result != null) results.Add(result);
            }
            return results;
        }

        // ─── Ratings ─────────────────────────────────────────────────────────

        /// <summary>
        /// Fetches the community rating for a work from
        /// https://openlibrary.org/works/{key}/ratings.json
        /// Returns null on any error or if no ratings exist.
        /// </summary>
        public async Task<BookRating?> FetchRatingAsync(string workKey)
        {
            try
            {
                // workKey is like "/works/OL45883W" — strip leading slash for URL build
                string url = $"https://openlibrary.org{workKey}/ratings.json";
                var response = await _http.GetStringAsync(url);
                var doc = JsonDocument.Parse(response);
                var root = doc.RootElement;

                if (!root.TryGetProperty("summary", out var summary)) return null;

                double? average = null;
                int? count = null;

                if (summary.TryGetProperty("average", out var avg) &&
                    avg.ValueKind == JsonValueKind.Number)
                    average = avg.GetDouble();

                if (summary.TryGetProperty("count", out var cnt) &&
                    cnt.ValueKind == JsonValueKind.Number)
                    count = cnt.GetInt32();

                if (average == null || count == 0) return null;

                return new BookRating
                {
                    Average = average.Value,
                    Count = count ?? 0
                };
            }
            catch { return null; }
        }

        // ─── Recommendations ──────────────────────────────────────────────────

        /// <summary>
        /// Returns recommended books based on the given library contents.
        /// Never returns books whose keys appear in <paramref name="existingKeys"/>.
        /// </summary>
        public async Task<List<Recommendation>> GetRecommendationsAsync(
            List<Book> library, int maxResults = 10)
        {
            if (library.Count == 0) return new List<Recommendation>();

            var existingKeys = new HashSet<string>(library.Select(b => b.Key));

            var topAuthors = library
                .SelectMany(b => b.Authors)
                .GroupBy(a => a, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Take(3).Select(g => g.Key).ToList();

            var topSubjects = library
                .SelectMany(b => b.Subjects)
                .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Take(5).Select(g => g.Key).ToList();

            var candidates = new List<Recommendation>();

            foreach (var author in topAuthors.Take(2))
            {
                var books = await SearchByAuthorAsync(author, existingKeys);
                foreach (var b in books) { b.MatchReason = $"Because you like {author}"; candidates.Add(b); }
            }
            foreach (var subject in topSubjects.Take(3))
            {
                var books = await SearchBySubjectAsync(subject, existingKeys);
                foreach (var b in books) { b.MatchReason = $"Popular in {subject}"; candidates.Add(b); }
            }

            // Deduplicate
            var seen = new HashSet<string>();
            var dedup = new List<Recommendation>();
            foreach (var b in candidates) if (seen.Add(b.Key)) dedup.Add(b);

            // Score: +2 per matching author, +1 per matching subject
            return dedup
                .Select(b => new
                {
                    Book = b,
                    Score = b.Authors.Count(a => topAuthors.Contains(a, StringComparer.OrdinalIgnoreCase)) * 2
                          + b.Subjects.Count(s => topSubjects.Contains(s, StringComparer.OrdinalIgnoreCase))
                })
                .OrderByDescending(x => x.Score)
                .Take(maxResults)
                .Select(x => x.Book)
                .ToList();
        }

        // ─── Book Details (Works API) ─────────────────────────────────────────

        /// <summary>
        /// Fetches full details for a single work from
        /// https://openlibrary.org{key}.json.
        /// Basic fields are seeded immediately so the detail page renders
        /// while the description is still loading.
        /// </summary>
        public async Task<BookDetails> FetchDetailsAsync(
            string key, string title, List<string> authors,
            int? year, string? coverId, string? isbn, List<string> subjects)
        {
            var details = new BookDetails
            {
                Key = key,
                Title = title,
                Authors = authors,
                Year = year,
                CoverId = coverId,
                Isbn = isbn,
                Subjects = subjects,
            };

            try
            {
                string url = $"https://openlibrary.org{key}.json";
                var response = await _http.GetStringAsync(url);
                var doc = JsonDocument.Parse(response);
                var root = doc.RootElement;

                // Description can be a plain string OR { "type": ..., "value": "..." }
                if (root.TryGetProperty("description", out var desc))
                    details.Description = desc.ValueKind == JsonValueKind.String
                        ? desc.GetString() ?? ""
                        : desc.TryGetProperty("value", out var val)
                            ? val.GetString() ?? ""
                            : "";

                if (root.TryGetProperty("number_of_pages", out var pages)
                    && pages.ValueKind == JsonValueKind.Number)
                    details.PageCount = pages.GetInt32();

                details.Publishers = ReadStringArray(root, "publishers");

                // Works API returns covers as an array of ints e.g. "covers": [123456, -1]
                if (string.IsNullOrEmpty(details.CoverId)
                    && root.TryGetProperty("covers", out var covers)
                    && covers.ValueKind == JsonValueKind.Array)
                {
                    foreach (var c in covers.EnumerateArray())
                    {
                        if (c.ValueKind == JsonValueKind.Number)
                        {
                            var id = c.GetInt64();
                            if (id > 0) { details.CoverId = id.ToString(); break; }
                        }
                    }
                }

                // Enrich subjects from Works API
                var worksSubjects = ReadStringArray(root, "subjects", max: 12);
                if (worksSubjects.Count > details.Subjects.Count)
                    details.Subjects = worksSubjects;
            }
            catch { /* return partial details on any network / parse error */ }

            // Fetch rating in parallel — non-fatal if it fails
            try
            {
                details.Rating = await FetchRatingAsync(key);
            }
            catch { /* leave null */ }

            return details;
        }

        // ─── Private helpers ──────────────────────────────────────────────────

        private async Task<List<Recommendation>> SearchByAuthorAsync(
            string author, HashSet<string> exclude)
        {
            try
            {
                string url = $"https://openlibrary.org/search.json?author={Uri.EscapeDataString(author)}&limit=6" +
                             "&fields=key,title,author_name,first_publish_year,cover_i,isbn,subject";
                return await FetchRecommendations(url, exclude);
            }
            catch { return new List<Recommendation>(); }
        }

        private async Task<List<Recommendation>> SearchBySubjectAsync(
            string subject, HashSet<string> exclude)
        {
            try
            {
                string url = $"https://openlibrary.org/search.json?subject={Uri.EscapeDataString(subject)}&limit=6" +
                             "&fields=key,title,author_name,first_publish_year,cover_i,isbn,subject&sort=rating";
                return await FetchRecommendations(url, exclude);
            }
            catch { return new List<Recommendation>(); }
        }

        private async Task<List<Recommendation>> FetchRecommendations(
            string url, HashSet<string> excludeKeys)
        {
            var result = new List<Recommendation>();
            var response = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(response);

            foreach (var el in doc.RootElement.GetProperty("docs").EnumerateArray())
            {
                try
                {
                    string key = el.TryGetProperty("key", out var k) ? k.GetString() ?? "" : "";
                    if (excludeKeys.Contains(key)) continue;

                    result.Add(new Recommendation
                    {
                        Key = key,
                        Title = el.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown" : "Unknown",
                        Authors = ReadStringArray(el, "author_name"),
                        Subjects = ReadStringArray(el, "subject", max: 5),
                        Year = el.TryGetProperty("first_publish_year", out var fy) && fy.ValueKind == JsonValueKind.Number ? fy.GetInt32() : null,
                        CoverId = el.TryGetProperty("cover_i", out var ci) && ci.ValueKind == JsonValueKind.Number && ci.GetInt64() > 0 ? ci.GetInt64().ToString() : null,
                        Isbn = ReadFirstString(el, "isbn"),
                    });
                }
                catch { /* skip malformed records */ }
            }

            return result;
        }

        private static SearchResult? ParseSearchResult(JsonElement el)
        {
            try
            {
                return new SearchResult
                {
                    Key = el.TryGetProperty("key", out var k) ? k.GetString() ?? Guid.NewGuid().ToString() : Guid.NewGuid().ToString(),
                    Title = el.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown" : "Unknown",
                    Authors = ReadStringArray(el, "author_name"),
                    Subjects = ReadStringArray(el, "subject", max: 5),
                    Year = el.TryGetProperty("first_publish_year", out var fy) && fy.ValueKind == JsonValueKind.Number ? fy.GetInt32() : null,
                    CoverId = el.TryGetProperty("cover_i", out var ci) && ci.ValueKind == JsonValueKind.Number && ci.GetInt64() > 0 ? ci.GetInt64().ToString() : null,
                    Isbn = ReadFirstString(el, "isbn"),
                };
            }
            catch { return null; }
        }

        private static List<string> ReadStringArray(JsonElement el, string prop, int max = int.MaxValue)
        {
            var list = new List<string>();
            if (!el.TryGetProperty(prop, out var arr)) return list;
            foreach (var item in arr.EnumerateArray())
            {
                var s = item.GetString();
                if (s != null) list.Add(s);
                if (list.Count >= max) break;
            }
            return list;
        }

        private static string? ReadFirstString(JsonElement el, string prop)
        {
            if (!el.TryGetProperty(prop, out var arr) || arr.ValueKind != JsonValueKind.Array) return null;
            foreach (var item in arr.EnumerateArray()) return item.GetString();
            return null;
        }
    }
}