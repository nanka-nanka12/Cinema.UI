using Cinema.Application.Services.Interfaces;
using Cinema.Domain.Models;
using static Cinema.Domain.Interfaces.IICinemaRepository;
using static Cinema.Domain.Models.Booking;

namespace Cinema.Application.Services.Implementations;

public class BookingService : IBookingService
{
    private readonly ICinemaRepository _repository;
    private readonly IEmailService? _emailService;
    private readonly Action<string, string, string>? _logAction;

    private readonly List<Movie> _movies;
    private readonly List<Screening> _screenings;
    private readonly List<Booking> _bookings;

    public BookingService(
        ICinemaRepository repository,
        IEmailService? emailService = null,
        Action<string, string, string>? logAction = null)
    {
        _repository = repository;
        _emailService = emailService;
        _logAction = logAction;

        _movies = _repository.GetMovies();
        _screenings = _repository.GetScreenings();
        _bookings = _repository.GetBookings();
    }

    public IEnumerable<Movie> GetMovies(string? genre = null) =>
        _movies
            .Where(m => string.IsNullOrWhiteSpace(genre) ||
                        m.Genre.Contains(genre.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.Title);

    public IEnumerable<Screening> GetScreenings(string? movieId = null) =>
        _screenings
            .Where(s => string.IsNullOrWhiteSpace(movieId) ||
                        s.MovieId.Equals(movieId.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.StartTime);

    public Screening GetScreeningById(string screeningId) =>
        _screenings.FirstOrDefault(s => s.Id.Equals(screeningId.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

    public Booking BookSeat(string username, string userEmail, string screeningId, int row, int seatNumber, BookingStatus status)
    {
        if (status is not (BookingStatus.Reserved or BookingStatus.Purchased))
            throw new ArgumentException("სტატუსი უნდა იყოს Reserved ან Purchased.");

        var screening = GetScreeningById(screeningId);
        var seat = screening.Seats.FirstOrDefault(s => s.Row == row && s.Number == seatNumber)
            ?? throw new KeyNotFoundException("ასეთი ადგილი დარბაზში არ არსებობს.");

        if (seat.IsOccupied)
            throw new InvalidOperationException($"ადგილი {seat.Code} უკვე დაკავებულია.");

        decimal price = status == BookingStatus.Purchased
            ? decimal.Round(screening.BasePrice * 0.95m, 2)
            : screening.BasePrice;

        var booking = new Booking
        {
            Username = username,
            UserEmail = userEmail,
            ScreeningId = screening.Id,
            MovieTitle = screening.MovieTitle,
            ScreeningTime = screening.StartTime,
            SeatCode = seat.Code,
            Price = price,
            Status = status
        };

        seat.IsOccupied = true;
        seat.TicketCode = booking.TicketCode;
        _bookings.Add(booking);
        _repository.SaveAll(_movies, _screenings, _bookings);

        _logAction?.Invoke(username, $"BOOKING_{status.ToString().ToUpper()}",
            $"Ticket={booking.TicketCode}, Screening={screening.Id}, Seat={seat.Code}, Price={booking.Price}");

        return booking;
    }

    public IEnumerable<Booking> GetUserBookings(string username) =>
        _bookings
            .Where(b => b.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(b => b.CreatedAt);

    public void AddMovieWithScreening(string adminUsername, string title, string genre, int durationMinutes,
        string hallName, DateTime startTime, decimal basePrice, int rows, int seatsPerRow)
    {
        var movie = new Movie
        {
            Title = title.Trim(),
            Genre = genre.Trim(),
            DurationMinutes = durationMinutes
        };
        _movies.Add(movie);

        var screening = new Screening
        {
            MovieId = movie.Id,
            MovieTitle = movie.Title,
            HallName = hallName.Trim(),
            StartTime = startTime,
            BasePrice = basePrice,
            Seats = Screening.CreateSeats(rows, seatsPerRow)
        };
        _screenings.Add(screening);

        _repository.SaveAll(_movies, _screenings, _bookings);
        _logAction?.Invoke(adminUsername, "ADD_MOVIE_SCREENING",
            $"Movie={movie.Title}, Screening={screening.Id}, Hall={screening.HallName}");
    }

    public (decimal PurchasedRevenue, decimal ReservedAmount, int ActiveCount) GetRevenueSummary()
    {
        var active = _bookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
        decimal purchased = active.Where(b => b.Status == BookingStatus.Purchased).Sum(b => b.Price);
        decimal reserved = active.Where(b => b.Status == BookingStatus.Reserved).Sum(b => b.Price);
        return (purchased, reserved, active.Count);
    }
}
