using MovieLens.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MovieLens.Views
{
    public static class ReportView
    {
        public static void SaveCSV(string reportName, List<ReportRow> rows, string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            string filePath = Path.Combine(outputDir, $"{reportName}.csv");

            var sb = new StringBuilder();
            sb.AppendLine("Rank,MovieId,Title,AverageRating,RatingCount");

            int rank = 1;
            foreach (var r in rows)
                sb.AppendLine($"{rank},{r.MovieId},\"{Escape(r.Title)}\",{r.Avg:F3},{r.Count}").Replace("\"", "\"\"");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            Console.WriteLine($"✅ {reportName}.csv saved ({rows.Count} rows)");
        }

        private static string Escape(string text) =>
            text?.Replace("\"", "\"\"") ?? "";
    }
}
