using MovieLens.Controllers;
using System;
using System.Diagnostics;
using System.IO;

namespace MovieLens
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("🎬 MovieLens OLAP - 10M Dataset (Single vs Multi-thread Comparison)\n");

            Console.Write("Enter path to MovieLens 10M folder (containing movies.dat, ratings.dat): ");
            string path = Console.ReadLine().Trim('"');

            if (!File.Exists(Path.Combine(path, "movies.dat")) || !File.Exists(Path.Combine(path, "ratings.dat")))
            {
                Console.WriteLine("❌ movies.dat or ratings.dat not found.");
                return;
            }

            var movies = Controller10M.LoadMovies(path);

            // ---------- SINGLE THREAD ----------
            Console.WriteLine("\n⚙️ Running in SINGLE-THREAD mode...");
            var swSingle = Stopwatch.StartNew();
            var aggSingle = Controller10M.ProcessRatings(path, movies, chunkSize: 10000, threadCount: 1);
            Controller10M.GenerateReports(movies, aggSingle, "Reports10M_Single");
            swSingle.Stop();
            double timeSingle = swSingle.Elapsed.TotalSeconds;
            Console.WriteLine($"✅ Single-thread completed in {timeSingle:F2} seconds\n");

            // ---------- MULTI THREAD ----------
            Console.WriteLine("⚙️ Running in MULTI-THREAD mode...");
            var swMulti = Stopwatch.StartNew();
            var aggMulti = Controller10M.ProcessRatings(path, movies, chunkSize: 10000, threadCount: Environment.ProcessorCount);
            Controller10M.GenerateReports(movies, aggMulti, "Reports10M_Multi");
            swMulti.Stop();
            double timeMulti = swMulti.Elapsed.TotalSeconds;
            Console.WriteLine($"✅ Multi-thread completed in {timeMulti:F2} seconds\n");

            // ---------- SUMMARY ----------
            var summaryFile = "ProcessingTime_Comparison.csv";
            File.WriteAllText(summaryFile,
                "Mode,ProcessingTime_Seconds\n" +
                $"SingleThread,{timeSingle:F2}\n" +
                $"MultiThread,{timeMulti:F2}\n");

            Console.WriteLine("📊 Summary written to ProcessingTime_Comparison.csv");
            Console.WriteLine("All reports generated successfully ✅");
        }
    }
}
