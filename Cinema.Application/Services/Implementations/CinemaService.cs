using Cinema.Domain.Models;
using Cinema.Application.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using static Cinema.Domain.Models.Booking;

namespace Cinema.Application.Services.Implementations
{


    public record ScreeningOverviewItem(
        string ScreeningId,
        string Title,
        string Genre,
        int DurationMinutes,
        string AgeRating,
        string Date,
        string Time,
        string HallName,
        decimal BasePrice
    );

    public class CinemaService
    {
        private readonly List<Movie> _movies;
        private readonly List<Screening> _screenings;
        private readonly List<Booking> _bookings;
        private readonly List<Ticket> _tickets;
        private readonly IEmailService? _emailService;
        private readonly Action<string, string, string>? _logAction;

        public CinemaService(
            List<Movie> movies,
            List<Screening> screenings,
            List<Booking> bookings,
            List<Ticket> tickets,
            IEmailService? emailService = null,
            Action<string, string, string>? logAction = null)
        {
            _movies = movies;
            _screenings = screenings;
            _bookings = bookings;
            _tickets = tickets;
            _emailService = emailService;
            _logAction = logAction;
        }

        // 1. ფილმებისა და სეანსების ნახვა
        public IEnumerable<ScreeningOverviewItem> GetScreeningsOverview()
        {
            return from s in _screenings
                   join m in _movies on s.MovieId equals m.Id
                   orderby s.StartTime
                   select new ScreeningOverviewItem(
                       s.Id,
                       string.IsNullOrWhiteSpace(m.Title) ? s.MovieTitle : m.Title,
                       m.Genre,
                       m.DurationMinutes,
                       m.AgeRating,
                       s.StartTime.ToString("yyyy-MM-dd"),
                       s.StartTime.ToString("HH:mm"),
                       s.HallName,
                       s.BasePrice
                   );
        }

      

  

          public Booking BookSeat(User user, string screeningId, int row, int number, decimal vipMultiplier = 1.5m)
        {
            if (user is null || string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Email))
                throw new ArgumentException("მომხმარებლის მონაცემები სავალდებულოა.");
            if (row <= 0 || number <= 0)
                throw new ArgumentOutOfRangeException(nameof(row), "რიგი და ადგილის ნომერი დადებითი უნდა იყოს.");
            if (vipMultiplier < 1m || vipMultiplier > 10m)
                throw new ArgumentOutOfRangeException(nameof(vipMultiplier), "VIP ფასის კოეფიციენტი არასწორია.");

            var screening = _screenings.FirstOrDefault(s => s.Id == screeningId)
                ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

            if (screening.IsCancelled || screening.StartTime <= DateTime.Now)
                throw new InvalidOperationException("წარსულ ან გაუქმებულ სეანსზე დაჯავშნა შეუძლებელია.");
            if (screening.BasePrice <= 0)
                throw new InvalidOperationException("სეანსის ფასი დადებითი უნდა იყოს.");

            var seat = screening.Seats.FirstOrDefault(s => s.Row == row && s.Number == number)
                ?? throw new KeyNotFoundException("მითითებული ადგილი არ არსებობს.");

            if (seat.IsOccupied)
                throw new InvalidOperationException("ეს ადგილი უკვე დაკავებულია. აირჩიეთ თავისუფალი ადგილი.");

            int maxRow = screening.Seats.Count > 0 ? screening.Seats.Max(s => s.Row) : 0;
            bool isVip = maxRow > 0 && seat.Row == maxRow;
            decimal seatPrice = isVip ? Math.Round(screening.BasePrice * vipMultiplier, 2) : screening.BasePrice;
            if (seatPrice <= 0)
                throw new InvalidOperationException("ჯავშნის ფასი დადებითი უნდა იყოს.");

            var booking = new Booking
            {
                Username = user.UserName,
                UserEmail = user.Email,
                ScreeningId = screening.Id,
                MovieTitle = screening.MovieTitle,
                ScreeningTime = screening.StartTime,
                SeatCode = seat.Code,
                Price = seatPrice,
                Status = BookingStatus.Reserved
            };

            booking.TicketCode = isVip
                ? $"VIP-{Random.Shared.Next(100000, 999999)}"
                : $"STD-{Random.Shared.Next(100000, 999999)}";

            seat.Book(booking.TicketCode);
            _bookings.Add(booking);
            return booking;
        }

     

        

        // 3. ბილეთის ყიდვა ჯავშნის საფუძველზე
        public Ticket BuyTicket(string username, string bookingId)
        {
            var booking = _bookings.FirstOrDefault(b =>
                b.Id == bookingId &&
                string.Equals(b.Username, username, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("ჯავშანი ვერ მოიძებნა.");

            if (booking.Status != Booking.BookingStatus.Reserved)
                throw new InvalidOperationException("ბილეთების ყიდვა შესაძლებელია მხოლოდ აქტიურ (Reserved) ჯავშანზე.");

            bool isVip = booking.TicketCode.StartsWith("VIP-", StringComparison.OrdinalIgnoreCase);

            Ticket ticket = isVip
                ? new VipTicket { BookingId = booking.Id, Code = booking.TicketCode, Price = Math.Max(0m, booking.Price) }
                : new StandardTicket { BookingId = booking.Id, Code = booking.TicketCode, Price = Math.Max(0m, booking.Price) };

            booking.Status = Booking.BookingStatus.Purchased;
            _tickets.Add(ticket);

            try
            {
                _emailService?.SendTicketConfirmation(
                    booking.UserEmail, booking.MovieTitle, booking.ScreeningTime,
                    _screenings.First(s => s.Id == booking.ScreeningId).HallName,
                    booking.SeatCode, ticket.CalculatePrice(), ticket.Code);
            }
            catch (Exception ex)
            {
                _logAction?.Invoke(username, "EMAIL_ERROR", ex.Message);
            }

            _logAction?.Invoke(username, "TICKET_PURCHASED", $"Booking={booking.Id}, Ticket={ticket.Code}");
            return ticket;
        }

        // 4. საკუთარი აქტიური ჯავშნის გაუქმება და ადგილის გათავისუფლება
        public void CancelBooking(string username, string bookingId)
        {
            var booking = _bookings.FirstOrDefault(b =>
                b.Id == bookingId &&
                string.Equals(b.Username, username, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("ჯავშანი ვერ მოიძებნა.");

            if (booking.Status != Booking.BookingStatus.Reserved)
                throw new InvalidOperationException("მხოლოდ აქტიური (Reserved) ჯავშნის გაუქმებაა შესაძლებელი.");

            var screening = _screenings.FirstOrDefault(s => s.Id == booking.ScreeningId);
            var seat = screening?.Seats.FirstOrDefault(s => s.Code == booking.SeatCode);
            if (seat != null)
            {
                seat.Cancel();
            }

            booking.Status = Booking.BookingStatus.Cancelled;
        }

        // 5. ადმინისტრატორის ფუნქციები
        public Movie AddMovie(string title, string genre, int durationMinutes, string ageRating)
        {
            var movie = new Movie
            {
                Title = title,
                Genre = genre,
                DurationMinutes = durationMinutes,
                AgeRating = ageRating
            };
            _movies.Add(movie);
            return movie;
        }

        public void EditMovie(string movieId, string title, string genre, int durationMinutes, string ageRating)
        {
            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("ფილმი ვერ მოიძებნა.");

            movie.Title = title;
            movie.Genre = genre;
            movie.DurationMinutes = durationMinutes;
            movie.AgeRating = ageRating;

            foreach (var s in _screenings.Where(s => s.MovieId == movieId))
            {
                s.MovieTitle = title;
            }
        }

        public void DeleteMovie(string movieId)
        {
            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("ფილმი ვერ მოიძებნა.");

            var removedScreeningIds = _screenings
                .Where(s => s.MovieId == movieId)
                .Select(s => s.Id)
                .ToHashSet();

            foreach (var b in _bookings.Where(b => removedScreeningIds.Contains(b.ScreeningId) && b.Status == Booking.BookingStatus.Reserved))
            {
                b.Status = Booking.BookingStatus.Cancelled;
            }

            _movies.Remove(movie);
            _screenings.RemoveAll(s => s.MovieId == movieId);
        }

        public Screening CreateScreening(
            string movieId,
            string hallName,
            DateTime startTime,
            decimal basePrice,
            int rows = 5,
            int seatsPerRow = 8)
        {
            if (string.IsNullOrWhiteSpace(movieId) || string.IsNullOrWhiteSpace(hallName))
                throw new ArgumentException("ფილმის ID და დარბაზი სავალდებულოა.");
            if (startTime <= DateTime.Now)
                throw new ArgumentException("ახალი სეანსი წარსულში ვერ დაინიშნება.");
            if (basePrice <= 0)
                throw new ArgumentException("ფასი დადებითი უნდა იყოს.");

            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("ფილმი ვერ მოიძებნა.");
            const int defaultDurationMinutes = 180;
            DateTime endTime = startTime.AddMinutes(defaultDurationMinutes);
            bool overlaps = _screenings.Any(s =>
                !s.IsCancelled &&
                string.Equals(s.HallName, hallName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                startTime < s.StartTime.AddMinutes(defaultDurationMinutes) &&
                endTime > s.StartTime);
            if (overlaps)
                throw new InvalidOperationException("ამ დარბაზში სეანსები ერთმანეთს გადაფარავს.");

            var screening = new Screening
            {
                MovieId = movie.Id,
                MovieTitle = movie.Title,
                HallName = hallName,
                StartTime = startTime,
                BasePrice = basePrice,
                Seats = Screening.CreateSeats(rows, seatsPerRow)
            };

            _screenings.Add(screening);
            return screening;
        }

        public void CancelScreening(string screeningId)
        {
            var screening = _screenings.FirstOrDefault(s => s.Id.Equals(screeningId, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

            if (screening.IsCancelled)
                throw new InvalidOperationException("სეანსი უკვე გაუქმებულია.");

            screening.IsCancelled = true;
            var affectedBookings = _bookings
                .Where(b => b.ScreeningId == screening.Id && b.Status != Booking.BookingStatus.Cancelled)
                .ToList();

            foreach (var booking in affectedBookings)
            {
                screening.Seats.FirstOrDefault(s => s.Code == booking.SeatCode)?.Cancel();
                booking.Status = Booking.BookingStatus.Cancelled;

                try
                {
                    _emailService?.SendScreeningCancelledNotice(
                        booking.UserEmail, booking.MovieTitle, booking.ScreeningTime, booking.SeatCode);
                }
                catch (Exception ex)
                {
                    _logAction?.Invoke("system", "EMAIL_ERROR", ex.Message);
                }
            }

            _logAction?.Invoke("system", "SCREENING_CANCELLED",
                $"Screening={screening.Id}; Bookings={affectedBookings.Count}");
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

    public int GetFreeSeatCount(string screeningId) =>
        _screenings.FirstOrDefault(s => s.Id.Equals(screeningId, StringComparison.OrdinalIgnoreCase))?.FreeSeatCount
        ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

    public string? GetMostPopularMovie() => _bookings
        .Where(b => b.Status != Booking.BookingStatus.Cancelled)
        .GroupBy(b => b.MovieTitle)
        .OrderByDescending(g => g.Count())
        .Select(g => g.Key)
        .FirstOrDefault();
      }
}

