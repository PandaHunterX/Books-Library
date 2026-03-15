using System;
using System.Collections.Generic;

namespace BookLibrary.Models
{
    public class Book
    {
        public string Key { get; set; } = "";
        public string Title { get; set; } = "";
        public List<string> Authors { get; set; } = new();
        public List<string> Subjects { get; set; } = new();
        public int? Year { get; set; }
        public string? CoverId { get; set; }
        public string? Isbn { get; set; }
        public bool IsRead { get; set; }
        public DateTime DateAdded { get; set; } = DateTime.Now;

        // ── New persisted fields ──────────────────────────────────────────────

        /// <summary>User's personal star rating (0 = unrated, 1–5).</summary>
        public int Rating { get; set; }

        /// <summary>Free-text reading notes.</summary>
        public string? Notes { get; set; }

        /// <summary>Reading progress percentage 0–100.</summary>
        public int ReadingProgress { get; set; }
    }
}