namespace Cinema.Domain.Models
{
    public class Screening
    {
        public string Id { get; init; } = Guid.NewGuid().ToString("N")[..6].ToUpper();
        public string MovieId { get; set; } = string.Empty;
        public string MovieTitle { get; set; } = string.Empty;
        public string HallName { get; set; } = "Hall 1";
        public DateTime StartTime { get; set; }
        public decimal BasePrice { get; set; }
        public bool IsCancelled { get; set; }
        public List<Seat> Seats { get; set; } = new();

        public int FreeSeatCount => Seats.Count(s => !s.IsOccupied);

        public static List<Seat> CreateSeats(int rows, int seatsPerRow)
        {
            var seats = new List<Seat>();
            for (int r = 1; r <= rows; r++)
                for (int s = 1; s <= seatsPerRow; s++)
                    seats.Add(new Seat { Row = r, Number = s });
            return seats;
        }
    }
}
