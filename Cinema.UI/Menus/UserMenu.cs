using Cinema.Application.Services.Implementations;
using Cinema.Domain.Models;
using Cinema.UI.Menus;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.UI.Menus
{
	public class UserMenu
	{
       
            private readonly CinemaService _cinemaService;
            private readonly List<Screening> _screenings;
            private readonly List<Booking> _bookings;

            public UserMenu(CinemaService cinemaService, List<Screening> screenings, List<Booking> bookings)
            {
                _cinemaService = cinemaService;
                _screenings = screenings;
                _bookings = bookings;
            }

            public void ShowScreenings()
            {
                foreach (var item in _cinemaService.GetScreeningsOverview())
                {
                    Console.WriteLine(
                        $"{item.ScreeningId} | {item.Title} ({item.Genre}, {item.DurationMinutes} წთ, {item.AgeRating}) | " +
                        $"{item.Date} {item.Time} | დარბაზი: {item.HallName} | ფასი: {item.BasePrice}");
                }
            }

            public void ShowHall(string screeningId)
            {
                var screening = _screenings.FirstOrDefault(s => s.Id == screeningId);
                if (screening != null)
                    HallMapRenderer.Render(screening);
            }

            public Booking ReserveSeat(User user, string screeningId, int row, int number)
                => _cinemaService.BookSeat(user, screeningId, row, number);

            public Ticket PurchaseTicket(string username, string bookingId)
                => _cinemaService.BuyTicket(username, bookingId);

            public void CancelMyBooking(string username, string bookingId)
                => _cinemaService.CancelBooking(username, bookingId);

            public IEnumerable<Booking> GetUserBookings(string username)
                => _bookings.Where(b => string.Equals(b.Username, username, StringComparison.OrdinalIgnoreCase));
        }
    }

