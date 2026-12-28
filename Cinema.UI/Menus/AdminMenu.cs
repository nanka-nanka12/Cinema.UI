using Cinema.Application.Services.Implementations;
using Cinema.Application.Services.Interfaces;
using Cinema.Domain.Models;
using Cinema.Infrastructure.Repositories;

namespace Cinema.UI.Menus;

public class AdminMenu
{
    private readonly IBookingService? _bookingService;
    private readonly CinemaService? _cinemaService;
    private readonly LogRepository? _logRepository;
    private readonly string _adminUsername;

    public AdminMenu(IBookingService bookingService, string adminUsername, LogRepository? logRepository = null)
    {
        _bookingService = bookingService;
        _adminUsername = adminUsername;
        _logRepository = logRepository;
    }

    public AdminMenu(CinemaService cinemaService)
    {
        _cinemaService = cinemaService;
        _adminUsername = "admin";
    }

    public void Show()
    {
        if (_bookingService is null)
            throw new InvalidOperationException("Booking service არ არის ინიციალიზებული.");

        while (true)
        {
            Console.WriteLine($"\n=== ადმინისტრატორის მენიუ ({_adminUsername}) ===");
            Console.WriteLine("1. ახალი ფილმისა და სეანსის დამატება");
            Console.WriteLine("2. სტატისტიკა");
            Console.WriteLine("3. ლოგების ნახვა");
            Console.WriteLine("4. სეანსის გაუქმება");
            Console.WriteLine("0. გამოსვლა");
            Console.Write("აირჩიეთ: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": RunSafely(AddMovieAndScreening); break;
                case "2": RunSafely(ShowStatistics); break;
                case "3": RunSafely(ShowLogs); break;
                case "4": RunSafely(CancelScreeningFromMenu); break;
                case "0":
                    _logRepository?.Log($"Admin {_adminUsername} logged out.");
                    return;
                default:
                    Console.WriteLine("არასწორი არჩევანი.");
                    break;
            }
        }
    }

    private static void RunSafely(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"შეცდომა: {ex.Message}");
        }
    }

    private void AddMovieAndScreening()
    {
        if (_bookingService is null)
            throw new InvalidOperationException("Booking service არ არის ინიციალიზებული.");

        Console.Write("ფილმის სახელი: ");
        string title = Console.ReadLine()?.Trim() ?? string.Empty;
        Console.Write("ჟანრი: ");
        string genre = Console.ReadLine()?.Trim() ?? string.Empty;
        Console.Write("ხანგრძლივობა წუთებში: ");
        if (!int.TryParse(Console.ReadLine(), out int duration))
            throw new ArgumentException("ხანგრძლივობა არასწორია.");
        Console.Write("დარბაზი: ");
        string hall = Console.ReadLine()?.Trim() ?? string.Empty;
        Console.Write("თარიღი და დრო: ");
        if (!DateTime.TryParse(Console.ReadLine(), out DateTime startTime))
            throw new ArgumentException("თარიღი ან დრო არასწორია.");
        Console.Write("ფასი: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal price))
            throw new ArgumentException("ფასი არასწორია.");
        Console.Write("რიგების რაოდენობა: ");
        if (!int.TryParse(Console.ReadLine(), out int rows))
            throw new ArgumentException("რიგების რაოდენობა არასწორია.");
        Console.Write("ადგილები თითო რიგში: ");
        if (!int.TryParse(Console.ReadLine(), out int seatsPerRow))
            throw new ArgumentException("ადგილების რაოდენობა არასწორია.");

        _bookingService.AddMovieWithScreening(
            _adminUsername, title, genre, duration, hall, startTime, price, rows, seatsPerRow);
        Console.WriteLine("ფილმი და სეანსი წარმატებით დაემატა.");
    }

    private void ShowStatistics()
    {
        if (_bookingService is null)
            throw new InvalidOperationException("Booking service არ არის ინციალიზებული.");

        var summary = _bookingService.GetRevenueSummary();
        Console.WriteLine($"გაყიდვების შემოსავალი: {summary.PurchasedRevenue:0.00} ₾");
        Console.WriteLine($"რეზერვირებული თანხა: {summary.ReservedAmount:0.00} ₾");
        Console.WriteLine($"აქტიური ჯავშნები: {summary.ActiveCount}");
        Console.WriteLine($"ყველაზე პოპულარული ფილმი: {_bookingService.GetMostPopularMovie() ?? "მონაცემები არ არის"}");
    }

    private void ShowLogs()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Data", "logs.txt");
        if (!File.Exists(path))
        {
            Console.WriteLine("ლოგების ფაილი ჯერ არ არსებობს.");
            return;
        }

        foreach (string line in File.ReadLines(path).TakeLast(25))
            Console.WriteLine(line);
    }

    private void CancelScreeningFromMenu()
    {
        if (_bookingService is null)
            throw new InvalidOperationException("Booking service არ არის ინიციალიზებული.");

        Console.Write("სეანსის ID: ");
        string screeningId = Console.ReadLine()?.Trim() ?? string.Empty;
        _bookingService.CancelScreening(_adminUsername, screeningId);
        Console.WriteLine("სეანსი, ჯავშნები და ადგილები გაუქმდა.");
    }

    public Movie AddMovie(string title, string genre, int durationMinutes, string ageRating) =>
        (_cinemaService ?? throw new InvalidOperationException("Cinema service არ არის ინიციალიზებული."))
        .AddMovie(title, genre, durationMinutes, ageRating);

    public void EditMovie(string movieId, string title, string genre, int durationMinutes, string ageRating) =>
        (_cinemaService ?? throw new InvalidOperationException("Cinema service არ არის ინიციალიზებული."))
        .EditMovie(movieId, title, genre, durationMinutes, ageRating);

    public void DeleteMovie(string movieId) =>
        (_cinemaService ?? throw new InvalidOperationException("Cinema service არ არის ინ初始化ებული."))
        .DeleteMovie(movieId);

    public Screening CreateScreening(string movieId, string hallName, DateTime startTime, decimal basePrice) =>
        (_cinemaService ?? throw new InvalidOperationException("Cinema service არ არის ინიციალიზებული."))
        .CreateScreening(movieId, hallName, startTime, basePrice);

    public void CancelScreening(string screeningId) =>
        (_cinemaService ?? throw new InvalidOperationException("Cinema service არ არის ინციალიზებული."))
        .CancelScreening(screeningId);
}

