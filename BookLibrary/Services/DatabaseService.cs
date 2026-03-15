using System;
using System.Collections.Generic;
using System.IO;
using BookLibrary.Models;
using Microsoft.Data.Sqlite;

namespace BookLibrary.Services
{
    /// <summary>
    /// Persists <see cref="Book"/> objects to a local SQLite database.
    /// Pure infrastructure — no UI or ViewModel dependencies.
    /// </summary>
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "grand_library.db");
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        // Internal constructor for tests / DI
        public DatabaseService(string dbPath)
        {
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            // Create table for new installs
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Books (
                    Key         TEXT PRIMARY KEY,
                    Title       TEXT NOT NULL,
                    Authors     TEXT,
                    Subjects    TEXT,
                    Year        INTEGER,
                    CoverId     TEXT,
                    Isbn        TEXT,
                    IsRead      INTEGER NOT NULL DEFAULT 0,
                    DateAdded   TEXT NOT NULL
                );";
            cmd.ExecuteNonQuery();

            // Migration: add Subjects column to databases created before MVVM refactor
            var migrate = conn.CreateCommand();
            migrate.CommandText = @"
                ALTER TABLE Books ADD COLUMN Subjects TEXT;";
            try { migrate.ExecuteNonQuery(); }
            catch (SqliteException ex) when (ex.Message.Contains("duplicate column"))
            {
                // Column already exists — safe to ignore
            }
        }

        public List<Book> LoadAll()
        {
            var list = new List<Book>();
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Key, Title, Authors, Subjects, Year, CoverId, Isbn, IsRead, DateAdded " +
                "FROM Books ORDER BY DateAdded DESC;";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Book
                {
                    Key = reader.GetString(0),
                    Title = reader.GetString(1),
                    Authors = ParseList(reader.IsDBNull(2) ? "" : reader.GetString(2)),
                    Subjects = ParseList(reader.IsDBNull(3) ? "" : reader.GetString(3)),
                    Year = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    CoverId = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Isbn = reader.IsDBNull(6) ? null : reader.GetString(6),
                    IsRead = reader.GetInt32(7) == 1,
                    DateAdded = DateTime.Parse(reader.GetString(8))
                });
            }
            return list;
        }

        public void Upsert(Book book)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Books (Key, Title, Authors, Subjects, Year, CoverId, Isbn, IsRead, DateAdded)
                VALUES ($key, $title, $authors, $subjects, $year, $coverId, $isbn, $isRead, $dateAdded)
                ON CONFLICT(Key) DO UPDATE SET
                    Title=$title, Authors=$authors, Subjects=$subjects, Year=$year,
                    CoverId=$coverId, Isbn=$isbn, IsRead=$isRead;";
            cmd.Parameters.AddWithValue("$key", book.Key);
            cmd.Parameters.AddWithValue("$title", book.Title);
            cmd.Parameters.AddWithValue("$authors", string.Join("|", book.Authors));
            cmd.Parameters.AddWithValue("$subjects", string.Join("|", book.Subjects));
            cmd.Parameters.AddWithValue("$year", book.Year.HasValue ? book.Year.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("$coverId", (object?)book.CoverId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$isbn", (object?)book.Isbn ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$isRead", book.IsRead ? 1 : 0);
            cmd.Parameters.AddWithValue("$dateAdded", book.DateAdded.ToString("o"));
            cmd.ExecuteNonQuery();
        }

        public void Delete(string key)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Books WHERE Key = $key;";
            cmd.Parameters.AddWithValue("$key", key);
            cmd.ExecuteNonQuery();
        }

        private static List<string> ParseList(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<string>();
            return new List<string>(raw.Split('|', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}