using System.Collections.Generic;

namespace MovieLens.Models
{
    public class Movie
    {
        public int MovieId { get; set; }
        public string Title { get; set; }
        public List<string> Genres { get; set; } = new List<string>();
    }

    public class Rating
    {
        public int UserId { get; set; }
        public int MovieId { get; set; }
        public double Score { get; set; }
    }

    public class ReportRow
    {
        public int MovieId { get; set; }
        public string Title { get; set; }
        public double Avg { get; set; }
        public int Count { get; set; }
    }
}
