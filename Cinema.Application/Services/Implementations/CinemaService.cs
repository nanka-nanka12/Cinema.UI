using Cinema.Domain.Models;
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

        public CinemaService(
            List<Movie> movies,
            List<Screening> screenings,
            List<Booking> bookings,
            List<Ticket> tickets)
        {
            _movies = movies;
            _screenings = screenings;
            _bookings = bookings;
            _tickets = tickets;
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
            var screening = _screenings.FirstOrDefault(s => s.Id == screeningId)
                ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

            var seat = screening.Seats.FirstOrDefault(s => s.Row == row && s.Number == number)
                ?? throw new KeyNotFoundException("მითითებული ადგილი არ არსებობს.");

            if (seat.IsOccupied)
                throw new InvalidOperationException("ეს ადგილი უკვე დაკავებულია. აირჩიეთ თავისუფალი ადგილი.");

            int maxRow = screening.Seats.Count > 0 ? screening.Seats.Max(s => s.Row) : 0;
            bool isVip = maxRow > 0 && seat.Row == maxRow;
            decimal seatPrice = isVip ? Math.Round(screening.BasePrice * vipMultiplier, 2) : screening.BasePrice;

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

            if (isVip)
            {
                booking.TicketCode = $"VIP-{Random.Shared.Next(100000, 999999)}";
            }

            seat.IsOccupied = true;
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
                throw new InvalidOperationException("ბილეთის ყიდვა შესაძლებელია მხოლოდ აქტიურ (Reserved) ჯავშანზე.");

            bool isVip = booking.TicketCode.StartsWith("VIP-", StringComparison.OrdinalIgnoreCase);

            Ticket ticket = isVip
                ? new VipTicket
                {
                    BookingId = booking.Id,
                    Code = booking.TicketCode,
                    Price = booking.Price
                }
                : new StandardTicket
                {
                    BookingId = booking.Id,
                    Code = booking.TicketCode,
                    Price = booking.Price
                };

            booking.Status = Booking.BookingStatus.Purchased;
            _tickets.Add(ticket);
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
                seat.IsOccupied = false;
                seat.TicketCode = null;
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
            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("ფილმი ვერ მოიძებნა.");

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
            var screening = _screenings.FirstOrDefault(s => s.Id == screeningId)
                ?? throw new KeyNotFoundException("სეანსი ვერ მოიძებნა.");

            foreach (var booking in _bookings.Where(b => b.ScreeningId == screeningId && b.Status == Booking.BookingStatus.Reserved))
            {
                booking.Status = Booking.BookingStatus.Cancelled;
            }

            _screenings.Remove(screening);
   
        }



}
}

