using MovieLens.Models;
using MovieLens.Views;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MovieLens.Controllers
{
    public static class Controller10M
    {
        private static readonly string[] TargetGenres = { "Action", "Drama", "Comedy", "Fantasy" };

        // ---------- Load Movies.dat ----------
        public static Dictionary<int, Movie> LoadMovies(string path)
        {
            string file = Path.Combine(path, "movies.dat");
            var movies = new Dictionary<int, Movie>();

            foreach (var line in File.ReadLines(file))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split(new string[] { "::" }, StringSplitOptions.None);
                if (parts.Length < 2) continue;

                if (!int.TryParse(parts[0], out int id)) continue;

                string title = parts[1];
                var genres = new List<string>();

                if (parts.Length > 2)
                    genres = parts[2]
                        .Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(g => g.Trim())
                        .ToList();

                movies[id] = new Movie { MovieId = id, Title = title, Genres = genres };

            }

            Console.WriteLine($"Loaded {movies.Count} movies ✅");
            return movies;
        }

        // ---------- Process Ratings.dat in parallel ----------
        public static Aggregation ProcessRatings(string path, Dictionary<int, Movie> movies, int chunkSize = 10000, int threadCount = 0)
        {
            string file = Path.Combine(path, "ratings.dat");
            if (threadCount <= 0) threadCount = Environment.ProcessorCount;

            Console.WriteLine($"Processing ratings.dat with {threadCount} threads...");

            var results = new ConcurrentBag<Aggregation>();
            var lines = File.ReadLines(file);
            var chunks = lines
                .Select((line, index) => new { line, index })
                .GroupBy(x => x.index / chunkSize)
                .Select(g => g.Select(x => x.line).ToList())
                .ToList();

            Parallel.ForEach(chunks, new ParallelOptions { MaxDegreeOfParallelism = threadCount }, chunk =>
            {
                var local = new Aggregation();

                foreach (var line in chunk)
                {
                    var p = line.Split(new string[] { "::" }, StringSplitOptions.None);
                    if (p.Length < 3) continue;

                    if (!int.TryParse(p[1], out int movieId)) continue;
                    if (!double.TryParse(p[2], out double score)) continue;

                    local.Add(local.MovieTotals, movieId, score);

                    if (movies.TryGetValue(movieId, out var m))
                    {
                        foreach (var g in m.Genres)
                        {
                            if (!local.GenreTotals.ContainsKey(g))
                                local.GenreTotals[g] = new Dictionary<int, (double, int)>();
                            local.Add(local.GenreTotals[g], movieId, score);
                        }
                    }
                }

                results.Add(local);
            });

            // Merge all partial aggregations
            var merged = new Aggregation();
            foreach (var r in results)
                merged.Merge(r);

            return merged;
        }

        // ---------- Aggregation class ----------
        public class Aggregation
        {
            public Dictionary<int, (double Sum, int Count)> MovieTotals = new();
            public Dictionary<string, Dictionary<int, (double Sum, int Count)>> GenreTotals = new();

            public void Add(Dictionary<int, (double Sum, int Count)> dict, int movieId, double score)
            {
                if (dict.TryGetValue(movieId, out var t))
                    dict[movieId] = (t.Sum + score, t.Count + 1);
                else
                    dict[movieId] = (score, 1);
            }

            public void Merge(Aggregation other)
            {
                MergeDict(MovieTotals, other.MovieTotals);
                foreach (var kv in other.GenreTotals)
                {
                    if (!GenreTotals.ContainsKey(kv.Key))
                        GenreTotals[kv.Key] = new Dictionary<int, (double, int)>();
                    MergeDict(GenreTotals[kv.Key], kv.Value);
                }
            }

            private void MergeDict(Dictionary<int, (double Sum, int Count)> target, Dictionary<int, (double Sum, int Count)> src)
            {
                foreach (var kv in src)
                {
                    if (target.TryGetValue(kv.Key, out var t))
                        target[kv.Key] = (t.Sum + kv.Value.Sum, t.Count + kv.Value.Count);
                    else
                        target[kv.Key] = kv.Value;
                }
            }
        }

        // ---------- Build reports ----------
        public static List<ReportRow> GetTopN(Dictionary<int, (double Sum, int Count)> source,
                                              Dictionary<int, Movie> movies, int n, int minRatings = 20)
        {
            return source
                .Where(kv => kv.Value.Count >= minRatings && movies.ContainsKey(kv.Key))
                .Select(kv => new ReportRow
                {
                    MovieId = kv.Key,
                    Title = movies[kv.Key].Title,
                    Avg = kv.Value.Sum / kv.Value.Count,
                    Count = kv.Value.Count
                })
                .OrderByDescending(r => r.Avg)
                .ThenByDescending(r => r.Count)
                .Take(n)
                .ToList();
        }

        public static void GenerateReports(Dictionary<int, Movie> movies, Aggregation agg, string outDir = "Reports10M")
        {
            // 👇 remove the old line that was here:
            // string outDir = "Reports10M";

            Directory.CreateDirectory(outDir);

            // General report
            ReportView.SaveCSV("Top10_General", GetTopN(agg.MovieTotals, movies, 10), outDir);

            // Genre reports
            foreach (var g in TargetGenres)
            {
                if (agg.GenreTotals.ContainsKey(g))
                    ReportView.SaveCSV($"Top10_{g}", GetTopN(agg.GenreTotals[g], movies, 10, 10), outDir);
            }

            Console.WriteLine($"✅ Reports generated in '{outDir}' folder.");
        }

    }
}
