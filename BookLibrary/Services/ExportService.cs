using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using BookLibrary.ViewModels;

namespace BookLibrary.Services
{
    /// <summary>
    /// Pure static utility — serialises the library to CSV or JSON.
    /// Depends on <see cref="BookItemViewModel"/> display properties only.
    /// </summary>
    public static class ExportService
    {
        public static string ExportToCsv(IEnumerable<BookItemViewModel> books)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Title,Authors,Year,IsRead,DateAdded");
            foreach (var b in books)
            {
                sb.AppendLine(
                    $"\"{Escape(b.Title)}\"," +
                    $"\"{Escape(b.AuthorDisplay)}\"," +
                    $"{b.Year?.ToString() ?? ""}," +
                    $"{(b.IsRead ? "Yes" : "No")}," +
                    $"{b.DateAdded:yyyy-MM-dd}");
            }
            return sb.ToString();
        }

        public static string ExportToJson(IEnumerable<BookItemViewModel> books)
        {
            var data = books.Select(b => new
            {
                title = b.Title,
                authors = b.Authors,
                year = b.Year,
                isRead = b.IsRead,
                dateAdded = b.DateAdded.ToString("yyyy-MM-dd")
            }).ToList();

            return JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        }

        public static void SaveToFile(string content, string filePath)
            => File.WriteAllText(filePath, content, Encoding.UTF8);

        private static string Escape(string s) => s.Replace("\"", "\"\"");
    }
}