using System.Collections.Generic;

namespace BookLibrary.Models
{
    /// <summary>
    /// Extended book data fetched on-demand from
    /// <c>https://openlibrary.org/works/{key}.json</c>.
    /// Not persisted to SQLite — always fetched fresh when the detail page opens.
    /// </summary>
    public class BookDetails
    {
        public string Key { get; set; } = "";
        public string Title { get; set; } = "";
        public List<string> Authors { get; set; } = new();
        public List<string> Subjects { get; set; } = new();
        public int? Year { get; set; }
        public string? CoverId { get; set; }
        public string? Isbn { get; set; }

        /// <summary>Full description / blurb from the Works record.</summary>
        public string Description { get; set; } = "";

        /// <summary>Total page count, if available.</summary>
        public int? PageCount { get; set; }

        /// <summary>Publisher name(s), if available.</summary>
        public List<string> Publishers { get; set; } = new();

        /// <summary>Community rating from OpenLibrary Ratings API. Null if unavailable.</summary>
        public BookRating? Rating { get; set; }

        /// <summary>Canonical OpenLibrary page, e.g. https://openlibrary.org/works/OL45883W</summary>
        public string OpenLibraryUrl => $"https://openlibrary.org{Key}";

        public string CoverUrl =>
            CoverId is { Length: > 0 } cid ? $"https://covers.openlibrary.org/b/id/{cid}-L.jpg" :
            Isbn is { Length: > 0 } isbn ? $"https://covers.openlibrary.org/b/isbn/{isbn}-L.jpg" : "";
    }
}