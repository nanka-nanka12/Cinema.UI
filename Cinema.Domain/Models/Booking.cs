namespace Cinema.Domain.Models
{
    public class Booking
    {
        public enum BookingStatus
        {
            Reserved,
            Purchased,
            Cancelled
        }



        public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8].ToUpper();
        public string TicketCode { get; init; } = $"TKT-{Random.Shared.Next(100000, 999999)}";
        public string Username { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string ScreeningId { get; set; } = string.Empty;
        public string MovieTitle { get; set; } = string.Empty;
        public DateTime ScreeningTime { get; set; }
        public string SeatCode { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public BookingStatus Status { get; set; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    }
}

