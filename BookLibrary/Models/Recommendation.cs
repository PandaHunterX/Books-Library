using System.Collections.Generic;

namespace BookLibrary.Models
{
    /// <summary>
    /// A suggested book produced by <c>OpenLibraryService.GetRecommendationsAsync</c>.
    /// Extends the basic book fields with a human-readable <see cref="MatchReason"/>
    /// explaining why it was suggested.
    /// </summary>
    public class Recommendation
    {
        public string Key { get; set; } = "";
        public string Title { get; set; } = "";
        public List<string> Authors { get; set; } = new();
        public List<string> Subjects { get; set; } = new();
        public int? Year { get; set; }
        public string? CoverId { get; set; }
        public string? Isbn { get; set; }

        /// <summary>e.g. "Because you like J.K. Rowling" or "Popular in Fantasy".</summary>
        public string MatchReason { get; set; } = "";

        public string CoverUrl =>
            CoverId is { Length: > 0 } cid ? $"https://covers.openlibrary.org/b/id/{cid}-M.jpg" :
            Isbn is { Length: > 0 } isbn ? $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg" : "";
    }
}