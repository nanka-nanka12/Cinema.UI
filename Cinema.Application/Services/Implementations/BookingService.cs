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

    public Booking BookSeat(string username, string userEmail, string screeningId, int row, int seatNumber, BookingStatus status, string? promoCode = null)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("მომხმარებლის სახელი და ელფოსტა სავალდებულოა.");
        if (row <= 0 || seatNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(row), "რიგი და ადგილი დადებითი უნდა იყოს.");
        if (status is not (BookingStatus.Reserved or BookingStatus.Purchased))
            throw new ArgumentException("სტატუსი უნდა იყოს Reserved ან Purchased.");

        var screening = GetScreeningById(screeningId);
        if (screening.IsCancelled || screening.StartTime <= DateTime.Now)
            throw new InvalidOperationException("წარსული ან გაუქმებული სეანსის დაჯავშნა შეუძლებელია.");

        var seat = screening.Seats.FirstOrDefault(s => s.Row == row && s.Number == seatNumber)
            ?? throw new KeyNotFoundException("ასეთი ადგილი დარბაზში არ существует.");
        if (seat.IsOccupied)
            throw new InvalidOperationException($"ადგილი {seat.Code} უკვე დაკავებულია.");
        if (screening.BasePrice <= 0)
            throw new InvalidOperationException("სეანსის ფასი დადებითი უნდა იყოს.");

        decimal price = status == BookingStatus.Purchased
            ? decimal.Round(screening.BasePrice * 0.95m, 2)
            : screening.BasePrice;
        price = DiscountCalculator.ApplyDiscount(price, promoCode);

        var ticketCode = $"T-{Guid.NewGuid():N}"[..10].ToUpperInvariant();

        var booking = new Booking
        {
            Username = username.Trim(), UserEmail = userEmail.Trim(), ScreeningId = screening.Id,
            MovieTitle = screening.MovieTitle, ScreeningTime = screening.StartTime, SeatCode = seat.Code,
            Price = Math.Max(0m, price), TicketCode = ticketCode, Status = status
        };

        seat.Book(ticketCode);
        _bookings.Add(booking);
        _repository.SaveAll(_movies, _screenings, _bookings);
        _logAction?.Invoke(username, $"BOOKING_{status.ToString().ToUpperInvariant()}",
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
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(hallName))
            throw new ArgumentException("ფილმის სახელი და დარბაზი სავალდებულოა.");
        if (startTime <= DateTime.Now)
            throw new ArgumentException("ახალი სეანსი წარსულში ვერ დაინიშნება.");
        if (durationMinutes <= 0 || basePrice <= 0 || rows <= 0 || seatsPerRow <= 0)
            throw new ArgumentException("ხანგრძლივობა, ფასი და ადგილების რაოდენობა დადებითი უნდა იყოს.");

        var endTime = startTime.AddMinutes(durationMinutes);
        bool overlaps = _screenings.Any(s =>
            !s.IsCancelled && s.HallName.Equals(hallName.Trim(), StringComparison.OrdinalIgnoreCase) &&
            startTime < s.StartTime.AddMinutes(180) && endTime > s.StartTime);
        if (overlaps)
            throw new InvalidOperationException("ამ დარბაზში სეანსები ერთმანეთს გადაფარავს.");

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

    public IEnumerable<Screening> SearchScreenings(string? genre = null, string? movieTitle = null, DateTime? date = null)
    {
        var query = from screening in _screenings
                    join movie in _movies on screening.MovieId equals movie.Id into movieGroup
                    from movie in movieGroup.DefaultIfEmpty()
                    where !screening.IsCancelled
                    select new { screening, movie };

        if (!string.IsNullOrWhiteSpace(genre))
            query = query.Where(x => x.movie != null && x.movie.Genre.Contains(genre.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(movieTitle))
            query = query.Where(x => x.screening.MovieTitle.Contains(movieTitle.Trim(), StringComparison.OrdinalIgnoreCase));
        if (date.HasValue)
            query = query.Where(x => x.screening.StartTime.Date == date.Value.Date);

        return query.OrderBy(x => x.screening.StartTime).Select(x => x.screening).ToList();
    }

    public int GetFreeSeatCount(string screeningId) => GetScreeningById(screeningId).FreeSeatCount;

    public string? GetMostPopularMovie()
    {
        return _bookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .GroupBy(b => b.MovieTitle)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault();
    }

    public void CancelScreening(string adminUsername, string screeningId)
    {
        var screening = GetScreeningById(screeningId);
        if (screening.IsCancelled)
            throw new InvalidOperationException("სეანსი უკვე გაუქმებულია.");

        screening.IsCancelled = true;
        var activeBookings = _bookings
            .Where(b => b.ScreeningId == screening.Id && b.Status != BookingStatus.Cancelled)
            .ToList();

        foreach (var booking in activeBookings)
        {
            var seat = screening.Seats.FirstOrDefault(s => s.Code == booking.SeatCode);
            if (seat != null)
            {
                seat.Cancel();
            }

            booking.Status = BookingStatus.Cancelled;
            try
            {
                _emailService?.SendScreeningCancelledNotice(
                    booking.UserEmail, booking.MovieTitle, booking.ScreeningTime, booking.SeatCode);
            }
            catch (Exception ex)
            {
                _logAction?.Invoke(adminUsername, "EMAIL_ERROR", ex.Message);
            }
        }

        _repository.SaveAll(_movies, _screenings, _bookings);
        _logAction?.Invoke(adminUsername, "SCREENING_CANCELLED",
            $"Screening={screening.Id}, CancelledBookings={activeBookings.Count}");
    }
}
