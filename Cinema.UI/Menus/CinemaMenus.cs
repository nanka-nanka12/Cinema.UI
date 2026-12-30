using Cinema.Application.Services.Implementations;
using Cinema.Domain.Models;
using Cinema.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.UI.Menus
{
    public class CinemaMenu
    {
        private readonly UserMenu _userMenu;
        private readonly AdminMenu _adminMenu;
        private readonly CsvCinemaStorage _storage;
        private readonly List<Movie> _movies;
        private readonly List<Screening> _screenings;
        private readonly List<Booking> _bookings;
        private readonly List<Ticket> _tickets;

        public CinemaMenu(
            UserMenu userMenu,
            AdminMenu adminMenu,
            CsvCinemaStorage storage,
            List<Movie> movies,
            List<Screening> screenings,
            List<Booking> bookings,
            List<Ticket> tickets)
        {
            _userMenu = userMenu;
            _adminMenu = adminMenu;
            _storage = storage;
            _movies = movies;
            _screenings = screenings;
            _bookings = bookings;
            _tickets = tickets;
        }

        public void ShowForUser(User currentUser)
        {
            if (currentUser.Role == UserRole.Admin)
            {
                ShowAdminMenu();
            }
            else
            {
                ShowCustomerMenu(currentUser);
            }
        }

        private void ShowCustomerMenu(User user)
        {
            while (true)
            {
                Console.WriteLine("\n=== CUSTOMER MENU ===");
                Console.WriteLine("1. View movies and screenings");
                Console.WriteLine("2. View hall map");
                Console.WriteLine("3. Reserve a seat");
                Console.WriteLine("4. Buy a ticket (booking ID)");
                Console.WriteLine("5. View my bookings");
                Console.WriteLine("6. Cancel a booking");
                Console.WriteLine("7. Search screenings");
                Console.WriteLine("0. Logout");
                Console.Write("Choose: ");

                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            _userMenu.ShowScreenings();
                            break;

                        case "2":
                            Console.Write("Enter screening ID: ");
                            string hallScreeningId = (Console.ReadLine() ?? string.Empty).Trim();
                            _userMenu.ShowHall(hallScreeningId);
                            break;

                        case "3":
                            Console.Write("Enter screening ID: ");
                            string bookScreeningId = (Console.ReadLine() ?? string.Empty).Trim();
                            Console.Write("Row: ");
                            int row = int.Parse(Console.ReadLine() ?? "0");
                            Console.Write("Seat number: ");
                            int seatNumber = int.Parse(Console.ReadLine() ?? "0");

                            var booking = _userMenu.ReserveSeat(user, bookScreeningId, row, seatNumber);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            _storage.SaveBookings(_bookings);
                            Console.WriteLine($"Seat reserved! Booking ID: {booking.Id} | Code: {booking.TicketCode} | Price: {booking.Price}");
                            break;

                        case "4":
                            Console.Write("Enter booking ID: ");
                            string buyBookingId = (Console.ReadLine() ?? string.Empty).Trim();

                            var ticket = _userMenu.PurchaseTicket(user.UserName, buyBookingId);
                            _storage.SaveBookings(_bookings);
                            _storage.SaveTickets(_tickets);
                            Console.WriteLine($"Ticket purchased! Type: {ticket.TicketType} | Code: {ticket.Code} | Price: {ticket.Price}");
                            break;

                        case "5":
                            var myBookings = _userMenu.GetUserBookings(user.UserName).ToList();
                            if (myBookings.Count == 0)
                            {
                                Console.WriteLine("ჯავშნები არ მოიძებნა.");
                            }
                            else
                            {
                                foreach (var b in myBookings)
                                {
                                    Console.WriteLine($"{b.Id} | {b.MovieTitle} | {b.ScreeningTime:yyyy-MM-dd HH:mm} | ადგილი: {b.SeatCode} | ფასი: {b.Price} | სტატუსი: {b.Status}");
                                }
                            }
                            break;

                        case "6":
                            Console.Write("Enter booking ID to cancel: ");
                            string cancelBookingId = (Console.ReadLine() ?? string.Empty).Trim();

                            _userMenu.CancelMyBooking(user.UserName, cancelBookingId);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            _storage.SaveBookings(_bookings);
                            Console.WriteLine("Booking cancelled and seat released.");
                            break;

                        case "7":
                            Console.Write("Genre (optional): ");
                            string genre = Console.ReadLine()?.Trim() ?? string.Empty;
                            Console.Write("Movie title (optional): ");
                            string title = Console.ReadLine()?.Trim() ?? string.Empty;
                            Console.Write("Date yyyy-MM-dd (optional): ");
                            string dateText = Console.ReadLine()?.Trim() ?? string.Empty;
                            DateTime? date = null;
                            if (string.IsNullOrWhiteSpace(dateText))
                            {
                                date = null;
                            }
                            else if (DateTime.TryParse(dateText, out DateTime parsedDate))
                            {
                                date = parsedDate;
                            }
                            else
                            {
                                Console.WriteLine("თარიღის ფორმატი არასწორია.");
                                break;
                            }

                            _userMenu.SearchScreenings(genre, title, date);
                            break;

                        case "0":
                            return;

                        default:
                            Console.WriteLine("არასწორი არჩევანი.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"შეცდომა: {ex.Message}");
                }
            }
        }

        private void ShowAdminMenu()
        {
            while (true)
            {
                Console.WriteLine("\n=== ADMIN MENU ===");
                Console.WriteLine("1. Add movie");
                Console.WriteLine("2. Edit movie");
                Console.WriteLine("3. Delete movie");
                Console.WriteLine("4. Create screening");
                Console.WriteLine("5. Cancel screening");
                Console.WriteLine("6. View movies and screenings");
                Console.WriteLine("0. Logout");
                Console.Write("Choose: ");

                switch (Console.ReadLine()?.Trim())
                {
                    case "1": RunAdminAction(AddMovieFromMenu); break;
                    case "2": RunAdminAction(EditMovieFromMenu); break;
                    case "3": RunAdminAction(DeleteMovieFromMenu); break;
                    case "4": RunAdminAction(CreateScreeningFromMenu); break;
                    case "5": RunAdminAction(CancelScreeningFromMenu); break;
                    case "6": _userMenu.ShowScreenings(); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid choice."); break;
                }
            }
        }

        private static void RunAdminAction(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        private void AddMovieFromMenu()
        {
            Console.Write("Title: ");
            string title = Console.ReadLine()?.Trim() ?? string.Empty;
            Console.Write("Genre: ");
            string genre = Console.ReadLine()?.Trim() ?? string.Empty;
            Console.Write("Duration in minutes: ");
            if (!int.TryParse(Console.ReadLine(), out int duration))
                throw new ArgumentException("Duration must be a number.");
            Console.Write("Age rating: ");
            string ageRating = Console.ReadLine()?.Trim() ?? string.Empty;

            var movie = _movies.FirstOrDefault(m =>
                string.Equals(m.Title, title, StringComparison.OrdinalIgnoreCase));
            if (movie != null)
                throw new InvalidOperationException("A movie with this title already exists.");

            movie = new Movie
            {
                Title = title,
                Genre = genre,
                DurationMinutes = duration,
                AgeRating = ageRating
            };
            _movies.Add(movie);
            _storage.SaveMovies(_movies);
            Console.WriteLine($"Movie added. ID: {movie.Id}");
        }

        private void EditMovieFromMenu()
        {
            Console.Write("Movie ID: ");
            string movieId = Console.ReadLine()?.Trim() ?? string.Empty;
            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("Movie not found.");

            Console.Write("New title: ");
            movie.Title = Console.ReadLine()?.Trim() ?? movie.Title;
            Console.Write("New genre: ");
            movie.Genre = Console.ReadLine()?.Trim() ?? movie.Genre;
            Console.Write("New duration: ");
            if (!int.TryParse(Console.ReadLine(), out int duration) || duration <= 0)
                throw new ArgumentException("Duration must be a positive number.");
            movie.DurationMinutes = duration;
            Console.Write("New age rating: ");
            movie.AgeRating = Console.ReadLine()?.Trim() ?? movie.AgeRating;

            _storage.SaveMovies(_movies);
            Console.WriteLine("Movie updated.");
        }

        private void DeleteMovieFromMenu()
        {
            Console.Write("Movie ID: ");
            string movieId = Console.ReadLine()?.Trim() ?? string.Empty;
            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("Movie not found.");
            _movies.Remove(movie);
            _storage.SaveMovies(_movies);
            Console.WriteLine("Movie deleted.");
        }

        private void CreateScreeningFromMenu()
        {
            Console.Write("Movie ID: ");
            string movieId = Console.ReadLine()?.Trim() ?? string.Empty;
            Console.Write("Hall: ");
            string hall = Console.ReadLine()?.Trim() ?? string.Empty;
            Console.Write("Start date and time (yyyy-MM-dd HH:mm): ");
            if (!DateTime.TryParse(Console.ReadLine(), out DateTime startTime))
                throw new ArgumentException("Invalid date or time.");
            Console.Write("Price: ");
            if (!decimal.TryParse(Console.ReadLine(), out decimal price))
                throw new ArgumentException("Price must be a number.");
            Console.Write("Rows: ");
            if (!int.TryParse(Console.ReadLine(), out int rows) || rows <= 0)
                throw new ArgumentException("Rows must be positive.");
            Console.Write("Seats per row: ");
            if (!int.TryParse(Console.ReadLine(), out int seatsPerRow) || seatsPerRow <= 0)
                throw new ArgumentException("Seats per row must be positive.");

            var movie = _movies.FirstOrDefault(m => m.Id == movieId)
                ?? throw new KeyNotFoundException("Movie not found.");
            var screening = new Screening
            {
                MovieId = movie.Id,
                MovieTitle = movie.Title,
                HallName = hall,
                StartTime = startTime,
                BasePrice = price,
                Seats = Screening.CreateSeats(rows, seatsPerRow)
            };
            _screenings.Add(screening);
            _storage.SaveScreeningsAndSeats(_screenings);
            Console.WriteLine($"Screening created. ID: {screening.Id}");
        }

        private void CancelScreeningFromMenu()
        {
            Console.Write("Screening ID: ");
            string screeningId = Console.ReadLine()?.Trim() ?? string.Empty;
            var screening = _screenings.FirstOrDefault(s => s.Id == screeningId)
                ?? throw new KeyNotFoundException("Screening not found.");
            screening.IsCancelled = true;
            foreach (var booking in _bookings.Where(b =>
                b.ScreeningId == screeningId && b.Status == Booking.BookingStatus.Reserved))
            {
                booking.Status = Booking.BookingStatus.Cancelled;
                var seat = screening.Seats.FirstOrDefault(s => s.Code == booking.SeatCode);
                seat?.Cancel();
            }
            _storage.SaveScreeningsAndSeats(_screenings);
            _storage.SaveBookings(_bookings);
            Console.WriteLine("Screening cancelled and active bookings released.");
        }
    }


}
