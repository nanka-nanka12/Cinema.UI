using Cinema.Domain.Models;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Cinema.Domain.Interfaces;

namespace Cinema.Infrastructure.Repositories;

public class CinemaJsonData
{
    public List<Movie> Movies { get; set; } = new();
    public List<Screening> Screenings { get; set; } = new();
    public List<Booking> Bookings { get; set; } = new();
}

public class CinemaJsonRepository : IICinemaRepository.ICinemaRepository
{
    private readonly string _filePath;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public CinemaJsonRepository(string filePath)
    {
        _filePath = filePath;
    }

    private CinemaJsonData LoadData()
    {
        if (!File.Exists(_filePath))
        {
            var seed = CreateSeedData();
            SaveData(seed);
            return seed;
        }

        try
        {
            string json = File.ReadAllText(_filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                var seed = CreateSeedData();
                SaveData(seed);
                return seed;
            }

            return JsonSerializer.Deserialize<CinemaJsonData>(json, Options)
                ?? throw new InvalidDataException("Cinema JSON ფაილი ცარიელ ჩანაწერს შეიცავს.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Cinema JSON ფაილი დაზიანებულია: {_filePath}", ex);
        }
        catch (IOException ex)
        {
            throw new InvalidDataException($"Cinema JSON ფაილის წაკითხვა ვერ მოხერხდა: {_filePath}", ex);
        }
    }

    private void SaveData(CinemaJsonData data)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(_filePath,
                JsonSerializer.Serialize(data, Options), Encoding.UTF8);
        }
        catch (IOException ex)
        {
            throw new InvalidDataException($"Cinema JSON ფაილის შენახვა ვერ მოხერხდა: {_filePath}", ex);
        }
    }

    public List<Movie> GetMovies() => LoadData().Movies;
    public List<Screening> GetScreenings() => LoadData().Screenings;
    public List<Booking> GetBookings() => LoadData().Bookings;

    public void SaveAll(List<Movie> movies, List<Screening> screenings, List<Booking> bookings) =>
        SaveData(new CinemaJsonData
        {
            Movies = movies,
            Screenings = screenings,
            Bookings = bookings
        });

    private static CinemaJsonData CreateSeedData()
    {
        var movie1 = new Movie
        {
            Id = "M1",
            Title = "Dune: Part Two",
            Genre = "Sci-Fi",
            DurationMinutes = 166
        };
        var movie2 = new Movie
        {
            Id = "M2",
            Title = "Oppenheimer",
            Genre = "Drama",
            DurationMinutes = 180
        };

        var screening1 = new Screening
        {
            Id = "S1",
            MovieId = movie1.Id,
            MovieTitle = movie1.Title,
            HallName = "Hall 1",
            StartTime = DateTime.Today.AddHours(19),
            BasePrice = 18m,
            Seats = Screening.CreateSeats(5, 8)
        };
        var screening2 = new Screening
        {
            Id = "S2",
            MovieId = movie2.Id,
            MovieTitle = movie2.Title,
            HallName = "Hall 2",
            StartTime = DateTime.Today.AddHours(21),
            BasePrice = 15m,
            Seats = Screening.CreateSeats(4, 6)
        };

        return new CinemaJsonData
        {
            Movies = new List<Movie> { movie1, movie2 },
            Screenings = new List<Screening> { screening1, screening2 },
            Bookings = new List<Booking>()
        };
    }
}
