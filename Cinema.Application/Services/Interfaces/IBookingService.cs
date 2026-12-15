using Cinema.Domain.Models;
using static Cinema.Domain.Models.Booking;

namespace Cinema.Application.Services.Interfaces;

public interface IBookingService
{
    IEnumerable<Movie> GetMovies(string? genre = null);
    IEnumerable<Screening> GetScreenings(string? movieId = null);
    Screening GetScreeningById(string screeningId);
    Booking BookSeat(string username, string userEmail, string screeningId, int row, int seatNumber, BookingStatus status);
    IEnumerable<Booking> GetUserBookings(string username);
    void AddMovieWithScreening(string adminUsername, string title, string genre, int durationMinutes,
        string hallName, DateTime startTime, decimal basePrice, int rows, int seatsPerRow);
    (decimal PurchasedRevenue, decimal ReservedAmount, int ActiveCount) GetRevenueSummary();
}
