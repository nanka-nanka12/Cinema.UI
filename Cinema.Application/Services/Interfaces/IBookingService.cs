using Cinema.Domain.Models;
using static Cinema.Domain.Models.Booking;

namespace Cinema.Application.Services.Interfaces;

public interface IBookingService
{
    IEnumerable<Movie> GetMovies(string? genre = null);
    IEnumerable<Screening> GetScreenings(string? movieId = null);
    IEnumerable<Screening> SearchScreenings(string? genre = null, string? movieTitle = null, DateTime? date = null);
    Screening GetScreeningById(string screeningId);
    int GetFreeSeatCount(string screeningId);
    string? GetMostPopularMovie();
    Booking BookSeat(string username, string userEmail, string screeningId, int row, int seatNumber,
        BookingStatus status, string? promoCode = null);
    IEnumerable<Booking> GetUserBookings(string username);
    void AddMovieWithScreening(string adminUsername, string title, string genre, int durationMinutes,
        string hallName, DateTime startTime, decimal basePrice, int rows, int seatsPerRow);
    void CancelScreening(string adminUsername, string screeningId);
    (decimal PurchasedRevenue, decimal ReservedAmount, int ActiveCount) GetRevenueSummary();
}
