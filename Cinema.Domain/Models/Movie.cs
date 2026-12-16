namespace Cinema.Domain.Models
{
    public class Movie
    {
        public string Id { get; init; } = Guid.NewGuid().ToString("N")[..6].ToUpper();
        public string Title { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public string AgeRating { get; set; } = "PG-13";
    }
}

