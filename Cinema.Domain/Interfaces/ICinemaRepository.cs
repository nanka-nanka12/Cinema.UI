using Cinema.Domain.Models;

namespace Cinema.Domain.Interfaces
{
    public class IICinemaRepository
    {


        public interface ICinemaRepository
        {
            List<Movie> GetMovies();
            List<Screening> GetScreenings();
            List<Booking> GetBookings();
            void SaveAll(List<Movie> movies, List<Screening> screenings, List<Booking> bookings);
        }
    }
}
