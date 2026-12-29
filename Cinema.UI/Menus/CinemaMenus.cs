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
                Console.WriteLine("\n=== ადმინისტრატორის მენიუ ===");
                Console.WriteLine("1. ფილმის დამატება");
                Console.WriteLine("2. ფილმის რედაქტირება");
                Console.WriteLine("3. ფილმის წაშლა");
                Console.WriteLine("4. სეანსის შექმნა");
                Console.WriteLine("5. სეანსის გაუქმება");
                Console.WriteLine("6. სეანსების ნახვა");
                Console.WriteLine("0. გამოსვლა");
                Console.Write("აირჩიეთ: ");

                string choice = Console.ReadLine() ?? string.Empty;

                try
                {
                    switch (choice)
                    {
                        case "1":
                            Console.Write("სათაური: ");
                            string title = Console.ReadLine() ?? string.Empty;
                            Console.Write("ჟანრი: ");
                            string genre = Console.ReadLine() ?? string.Empty;
                            Console.Write("ხანგრძლივობა (წთ): ");
                            int duration = int.Parse(Console.ReadLine() ?? "0");
                            Console.Write("ასაკობრივი შეზღუდვა (მაგ. PG-13): ");
                            string rating = Console.ReadLine() ?? "PG-13";

                            var movie = _adminMenu.AddMovie(title, genre, duration, rating);
                            _storage.SaveMovies(_movies);
                            Console.WriteLine($"ფილმი დაემატა! ID: {movie.Id}");
                            break;

                        case "2":
                            Console.Write("შეიყვანეთ ფილმის ID: ");
                            string editId = (Console.ReadLine() ?? string.Empty).Trim();
                            Console.Write("ახალი სათაური: ");
                            string newTitle = Console.ReadLine() ?? string.Empty;
                            Console.Write("ახალი ჟანრი: ");
                            string newGenre = Console.ReadLine() ?? string.Empty;
                            Console.Write("ახალი ხანგრძლივობა (წთ): ");
                            int newDuration = int.Parse(Console.ReadLine() ?? "0");
                            Console.Write("ახალი ასაკობრივი შეზღუდვა: ");
                            string newRating = Console.ReadLine() ?? "PG-13";

                            _adminMenu.EditMovie(editId, newTitle, newGenre, newDuration, newRating);
                            _storage.SaveMovies(_movies);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            Console.WriteLine("ფილმი განახლდა.");
                            break;

                        case "3":
                            Console.Write("შეიყვანეთ წასაშლელი ფილმის ID: ");
                            string deleteId = (Console.ReadLine() ?? string.Empty).Trim();

                            _adminMenu.DeleteMovie(deleteId);
                            _storage.SaveMovies(_movies);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            _storage.SaveBookings(_bookings);
                            Console.WriteLine("ფილმი წაიშალა.");
                            break;

                        case "4":
                            foreach (var m in _movies)
                                Console.WriteLine($"ფილმი ID: {m.Id} | {m.Title} ({m.Genre}, {m.DurationMinutes} წთ)");

                            Console.Write("შეიყვანეთ ფილმის ID: ");
                            string movieId = (Console.ReadLine() ?? string.Empty).Trim();
                            Console.Write("დარბაზის სახელი: ");
                            string hallName = Console.ReadLine() ?? "Hall 1";
                            Console.Write("დაწყების დრო (yyyy-MM-dd HH:mm): ");
                            DateTime startTime = DateTime.Parse(Console.ReadLine() ?? string.Empty);
                            Console.Write("საბაზისო ფასი: ");
                            decimal basePrice = decimal.Parse(Console.ReadLine() ?? "0");

                            var screening = _adminMenu.CreateScreening(movieId, hallName, startTime, basePrice);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            Console.WriteLine($"სეანსი შეიქმნა! ID: {screening.Id}");
                            break;

                        case "5":
                            Console.Write("შეიყვანეთ გასაუქმებელი სეანსის ID: ");
                            string cancelScreeningId = (Console.ReadLine() ?? string.Empty).Trim();

                            _adminMenu.CancelScreening(cancelScreeningId);
                            _storage.SaveScreeningsAndSeats(_screenings);
                            _storage.SaveBookings(_bookings);
                            Console.WriteLine("სეანსი გაუქმდა.");
                            break;

                        case "6":
                            _userMenu.ShowScreenings();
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
    }


}
