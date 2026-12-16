
using Cinema.Application.Services.Implementations;
using Cinema.Application.Services.Interfaces;
using Cinema.Domain.Models;
using Cinema.Infrastructure.Repositories;

namespace Cinema.UI.Menus;

public class AdminMenu
{
    private readonly IBookingService _bookingService;
    private readonly LogRepository? _logRepository;
    private readonly string _adminUsername;

    public AdminMenu(
        IBookingService bookingService,
        string adminUsername,
        LogRepository? logRepository = null)
    {
        _bookingService = bookingService;
        _adminUsername = adminUsername;
        _logRepository = logRepository;
    }

    public void Show()
    {
        while (true)
        {
            Console.WriteLine($"\n=== ადმინისტრატორის მენიუ ({_adminUsername}) ===");
            Console.WriteLine("1. ახალი ფილმისა და სეანსის დამატება");
            Console.WriteLine("2. შემოსავლებისა და ბილეთების სტატისტიკა");
            Console.WriteLine("3. ოპერაციების ლოგების ნახვა");
            Console.WriteLine("0. გამოსვლა (Logout)");
            Console.Write("აირჩიეთ: ");

            string? choice = Console.ReadLine()?.Trim();

            try
            {
                switch (choice)
                {
                    case "1":
                        AddMovieAndScreening();
                        break;

                    case "2":
                        ShowStatistics();
                        break;

                    case "3":
                        ShowLogs();
                        break;

                    case "0":
                        _logRepository?.Log($"Admin {_adminUsername} logged out from AdminMenu.");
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

    private void AddMovieAndScreening()
    {
        Console.Write("ფილმის სახელი: ");
        string title = Console.ReadLine()?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(title))
        {
            Console.WriteLine("ფილმის სახელი სავალდებულოა.");
            return;
        }

        Console.Write("ჟანრი: ");
        string genre = Console.ReadLine()?.Trim() ?? "General";

        Console.Write("ხანგრძლივობა (წუთებში): ");
        if (!int.TryParse(Console.ReadLine(), out int duration) || duration <= 0)
        {
            Console.WriteLine("არასწორი ხანგრძლივობა.");
            return;
        }

        Console.Write("დარბაზის სახელი (მაგ. Hall 1): ");
        string hall = Console.ReadLine()?.Trim() ?? "Hall 1";
        if (string.IsNullOrWhiteSpace(hall))
            hall = "Hall 1";

        Console.Write("სეანსის თარიღი და დრო (მაგ. 2026-12-20 19:30): ");
        if (!DateTime.TryParse(Console.ReadLine(), out DateTime startTime))
        {
            Console.WriteLine("არასწორი თარიღის ფორმატი.");
            return;
        }

        Console.Write("ბილეთის საბაზისო ფასი (₾): ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal price) || price <= 0)
        {
            Console.WriteLine("არასწორი ფასი.");
            return;
        }

        Console.Write("რიგების რაოდენობა: ");
        if (!int.TryParse(Console.ReadLine(), out int rows) || rows <= 0)
        {
            Console.WriteLine("არასწორი რიგების რაოდენობა.");
            return;
        }

        Console.Write("ადგილების რაოდენობა თითო რიგში: ");
        if (!int.TryParse(Console.ReadLine(), out int seatsPerRow) || seatsPerRow <= 0)
        {
            Console.WriteLine("არასწორი ადგილების რაოდენობა.");
            return;
        }

        _bookingService.AddMovieWithScreening(
            _adminUsername, title, genre, duration, hall, startTime, price, rows, seatsPerRow);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("ახალი ფილმი და სეანსი წარმატებით დაემატა და შეინახა.");
        Console.ResetColor();
    }

    private void ShowStatistics()
    {
        var summary = _bookingService.GetRevenueSummary();

        Console.WriteLine("\n=== შემოსავლებისა და ბილეთების სტატისტიკა ===");
        Console.WriteLine($"გაყიდული ბილეთების შემოსავალი: {summary.PurchasedRevenue:0.00} ₾");
        Console.WriteLine($"დაჯავშნილი ბილეთების ღირებულება: {summary.ReservedAmount:0.00} ₾");
        Console.WriteLine($"აქტიური ბილეთების რაოდენობა: {summary.ActiveCount}");
    }

    private void ShowLogs()
    {
        Console.WriteLine("\n=== სისტემის ლოგები ===");

        if (_logRepository is null)
        {
            Console.WriteLine("LogRepository არ არის მიბმული.");
            return;
        }

        // თუ LogRepository-ში სხვა მეთოდის სახელი გაქვს (მაგ. GetAllLogs / ReadLogs), შეცვალე აქ
        string logFilePath = Path.Combine(AppContext.BaseDirectory, "Data", "logs.txt");
        if (!File.Exists(logFilePath))
        {
            Console.WriteLine("ლოგების ფაილი ჯერ ცარიელია ან არ მოიძებნა.");
            return;
        }

        var lines = File.ReadAllLines(logFilePath).TakeLast(25);
        foreach (var line in lines)
        {
            Console.WriteLine(line);
        }


    }
        private readonly CinemaService _cinemaService;

        public AdminMenu(CinemaService cinemaService)
        {
            _cinemaService = cinemaService;
        }

        public Movie AddMovie(string title, string genre, int durationMinutes, string ageRating)
            => _cinemaService.AddMovie(title, genre, durationMinutes, ageRating);

        public void EditMovie(string movieId, string title, string genre, int durationMinutes, string ageRating)
            => _cinemaService.EditMovie(movieId, title, genre, durationMinutes, ageRating);

        public void DeleteMovie(string movieId)
            => _cinemaService.DeleteMovie(movieId);

        public Screening CreateScreening(string movieId, string hallName, DateTime startTime, decimal basePrice)
            => _cinemaService.CreateScreening(movieId, hallName, startTime, basePrice);

        public void CancelScreening(string screeningId)
            => _cinemaService.CancelScreening(screeningId);
    }

