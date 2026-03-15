using System.Collections.Generic;

namespace BookLibrary.Models
{
    /// <summary>
    /// Raw result returned by the OpenLibrary search API.
    /// Intentionally separate from <see cref="Book"/> — a search hit is not
    /// yet a saved book and carries no persistence state (IsRead, DateAdded).
    /// </summary>
    public class SearchResult
    {
        public string Key { get; set; } = "";
        public string Title { get; set; } = "";
        public List<string> Authors { get; set; } = new();
        public List<string> Subjects { get; set; } = new();
        public int? Year { get; set; }
        public string? CoverId { get; set; }
        public string? Isbn { get; set; }

        public string CoverUrl =>
            CoverId is { Length: > 0 } cid ? $"https://covers.openlibrary.org/b/id/{cid}-M.jpg" :
            Isbn is { Length: > 0 } isbn ? $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg" : "";
    }
}