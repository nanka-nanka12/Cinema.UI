using Cinema.Domain.Models;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static Cinema.Domain.Interfaces.IICinemaRepository;

namespace Cinema.Infrastructure.Repositories;

public class CinemaJsonData
{
    public List<Movie> Movies { get; set; } = new();
    public List<Screening> Screenings { get; set; } = new();
    public List<Booking> Bookings { get; set; } = new();
}

public class CinemaJsonRepository(string filePath) : ICinemaRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private CinemaJsonData LoadData()
    {
        if (!File.Exists(filePath))
        {
            var seed = CreateSeedData();
            SaveData(seed);
            return seed;
        }

        string json = File.ReadAllText(filePath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(json))
        {
            var seed = CreateSeedData();
            SaveData(seed);
            return seed;
        }

        return JsonSerializer.Deserialize<CinemaJsonData>(json, Options) ?? CreateSeedData();
    }

    private void SaveData(CinemaJsonData data)
    {
        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, JsonSerializer.Serialize(data, Options), Encoding.UTF8);
    }

    public List<Movie> GetMovies() => LoadData().Movies;
    public List<Screening> GetScreenings() => LoadData().Screenings;
    public List<Booking> GetBookings() => LoadData().Bookings;

    public void SaveAll(List<Movie> movies, List<Screening> screenings, List<Booking> bookings) =>
        SaveData(new CinemaJsonData { Movies = movies, Screenings = screenings, Bookings = bookings });

    private static CinemaJsonData CreateSeedData()
    {
        var m1 = new Movie { Id = "M1", Title = "Dune: Part Two", Genre = "Sci-Fi", DurationMinutes = 166 };
        var m2 = new Movie { Id = "M2", Title = "Oppenheimer", Genre = "Drama", DurationMinutes = 180 };

        var s1 = new Screening
        {
            Id = "S1",
            MovieId = m1.Id,
            MovieTitle = m1.Title,
            HallName = "Hall 1",
            StartTime = DateTime.Today.AddHours(19),
            BasePrice = 18.00m,
            Seats = Screening.CreateSeats(5, 8)
        };

        var s2 = new Screening
        {
            Id = "S2",
            MovieId = m2.Id,
            MovieTitle = m2.Title,
            HallName = "Hall 2",
            StartTime = DateTime.Today.AddHours(21),
            BasePrice = 15.00m,
            Seats = Screening.CreateSeats(4, 6)
        };

        return new CinemaJsonData
        {
            Movies = [m1, m2],
            Screenings = [s1, s2],
            Bookings = []
        };
    }
}
