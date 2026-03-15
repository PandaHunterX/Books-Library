namespace BookLibrary.Models
{
    /// <summary>
    /// Community rating data returned by the OpenLibrary Ratings API.
    /// https://openlibrary.org/works/{key}/ratings.json
    /// </summary>
    public class BookRating
    {
        /// <summary>Average rating on a 1–5 scale.</summary>
        public double Average { get; set; }

        /// <summary>Total number of ratings submitted.</summary>
        public int Count { get; set; }

        /// <summary>Star display string, e.g. "★★★★☆"</summary>
        public string StarsDisplay
        {
            get
            {
                int filled = (int)Math.Round(Average);
                filled = Math.Clamp(filled, 0, 5);
                return new string('★', filled) + new string('☆', 5 - filled);
            }
        }

        /// <summary>Short summary, e.g. "4.2 / 5 (1,234 ratings)"</summary>
        public string SummaryDisplay =>
            $"{Average:F1} / 5  ({Count:N0} rating{(Count != 1 ? "s" : "")})";
    }
}