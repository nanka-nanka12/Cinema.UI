using Cinema.Application.Services.Interfaces;
using Cinema.Application.Services.Implementations;
using Cinema.Domain.Models;
using Cinema.Infrastructure.Repositories;

namespace Cinema.UI.Menus
{
    public class MainMenu
    {
        private readonly IUserService _userService;
        private readonly LogRepository _logRepository;
        public MainMenu(IUserService userService, LogRepository logRepository)
        {
            _userService = userService;
            _logRepository = logRepository;
        }

        public void Show()
        {


            string choice = "";
            while (choice != "0")
            {
                Console.WriteLine("Welcome to the Cinema Application!");
                Console.WriteLine("Please select an option:");
                Console.WriteLine("1. Register");
                Console.WriteLine("2. Login");
                Console.WriteLine("3. Verify");
                Console.WriteLine("0. Exit");

                choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        RunSafely(RegisterUser);
                        break;
                    case "2":
                        LoginUser();
                        break;
                    case "3":
                        RunSafely(VerifyUser);
                        break;
                    case "0":
                        Console.WriteLine("Exiting the application. Goodbye!");
                        break;
                    default:
                        Console.WriteLine("Invalid choice. Please try again.");
                        break;
                }
            }
        }




        private void RegisterUser()
        {
            Random random = new Random();
            User user = new User();
            Console.WriteLine("Enter user name");
            user.UserName = Console.ReadLine();
            Console.WriteLine("Enter user password");
            //user.Password = Console.ReadLine(); // hash
            user.Password = BCrypt.Net.BCrypt.HashPassword(Console.ReadLine());
            Console.WriteLine("Enter user email");
            user.Email = Console.ReadLine();
            user.IsActive = true;

            user.VerificationCode = random.Next(1000, 9999).ToString();
            user.IsVerified = false;
            Console.WriteLine("Enter role (User/Admin)");
            string roleText = Console.ReadLine()?.Trim() ?? "User";
            if (!Enum.TryParse(roleText, true, out UserRole role))
                throw new ArgumentException("Role must be User or Admin.");
            user.Role = role;

            //tODO
            //if(user.Role == UserRole.Admin)
            //{
            //	Console.WriteLine("Enter secret  word");
            //	return;
            //}


            _userService.RegisterUser(user);
            _logRepository.Log($"User {user.Email} registered with verification code {user.VerificationCode}.");
        }


        private void LoginUser()
        {
            Console.WriteLine("Enter user email");
            string email = Console.ReadLine()?.Trim();
            Console.WriteLine("Enter user password");
            string password = Console.ReadLine();
            try
            {
                _userService.LogInUser(email, password);
                User currentUser = _userService.GetUserByEmail(email);
                _logRepository.Log($"User {email} logged in.");
                Console.WriteLine($"Welcome, {currentUser.UserName}!");
                OpenCinemaMenu(currentUser);
            }
            catch (Exception ex)
            {
                _logRepository.Log($"Login error for {email}: {ex.Message}");
                Console.WriteLine($"Login failed: {ex.Message}");
            }
        }

        private void RunSafely(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _logRepository.Log($"UI error: {ex.Message}");
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        private void OpenCinemaMenu(User currentUser)
        {
            var storage = new CsvCinemaStorage();
            var movies = storage.LoadMovies();
            var screenings = storage.LoadScreenings();
            var bookings = storage.LoadBookings();
            var tickets = storage.LoadTickets();

            // Add the requested movies even when the old Demo Movie already exists.
            if (!movies.Any(movie => movie.Title.Equals("Harry Potter", StringComparison.OrdinalIgnoreCase)) ||
                !screenings.Any(screening => screening.MovieTitle.Equals("Harry Potter", StringComparison.OrdinalIgnoreCase)))
            {
                var demoMovies = new[]
                {
                    new Movie { Title = "Harry Potter", Genre = "Fantasy", DurationMinutes = 152, AgeRating = "PG-13" },
                    new Movie { Title = "The Maze Runner", Genre = "Sci-Fi", DurationMinutes = 113, AgeRating = "PG-13" },
                    new Movie { Title = "The Hunger Games", Genre = "Adventure", DurationMinutes = 142, AgeRating = "PG-13" },
                    new Movie { Title = "The Sixth Sense", Genre = "Thriller", DurationMinutes = 107, AgeRating = "PG-13" },
                    new Movie { Title = "Fight Club", Genre = "Drama", DurationMinutes = 139, AgeRating = "R" },
                    new Movie { Title = "Se7en", Genre = "Crime", DurationMinutes = 127, AgeRating = "R" },
                    new Movie { Title = "10 Things I Hate About You", Genre = "Romance", DurationMinutes = 97, AgeRating = "PG-13" },
                    new Movie { Title = "Divergent", Genre = "Action", DurationMinutes = 139, AgeRating = "PG-13" }
                };

                for (int i = 0; i < demoMovies.Length; i++)
                {
                    var movie = demoMovies[i];
                    movies.Add(movie);
                    screenings.Add(new Screening
                    {
                        MovieId = movie.Id,
                        MovieTitle = movie.Title,
                        HallName = $"Hall {(i % 4) + 1}",
                        StartTime = DateTime.Now.Date.AddDays(1).AddHours(10 + (i * 2)),
                        BasePrice = 12m + i,
                        Seats = Screening.CreateSeats(5, 10)
                    });
                }

                storage.SaveMovies(movies);
                storage.SaveScreeningsAndSeats(screenings);
            }

            var cinemaService = new CinemaService(movies, screenings, bookings, tickets);
            var userMenu = new UserMenu(cinemaService, screenings, bookings);
            var adminMenu = new AdminMenu(cinemaService);
            var cinemaMenu = new CinemaMenu(userMenu, adminMenu, storage, movies, screenings, bookings, tickets);
            cinemaMenu.ShowForUser(currentUser);
        }

        private void VerifyUser()
        {
            Console.WriteLine("Enter email");
            string email = Console.ReadLine();
            Console.WriteLine("Enter verification code");
            string code = Console.ReadLine();

            var user = _userService.GetUserByEmail(email);

            if (user is null)
                throw new InvalidOperationException("მომხმარებელი ვერ მოიძებნა.");

            if (user.VerificationCode == code)
            {
                user.IsVerified = true;
                _userService.UpdateUser(user);
                Console.WriteLine("User verified successfully");
                _logRepository.Log($"User {email} verified successfully.");
            }
            else
            {
                Console.WriteLine("Invalid verification code");
                _logRepository.Log($"User {email} Invalid verification code {code}");
            }



        }



        // registratio
        // login  // bCrypt. verify
        // verifcation
        // exit
    }
}
