

    using Cinema.Domain.Models;
    using global::Cinema.Domain.Models;
    using System.Globalization;
    using System.Text;

    namespace Cinema.Infrastructure.Repositories;

    public class CsvCinemaStorage
    {
        private readonly string _dataDir;

        public CsvCinemaStorage(string dataDir = "Data")
        {
            _dataDir = dataDir;
            Directory.CreateDirectory(_dataDir);
        }

        private string PathFor(string fileName) => Path.Combine(_dataDir, fileName);

        public List<Movie> LoadMovies()
        {
            var path = PathFor("movies.csv");
            if (!File.Exists(path)) return new();

            return File.ReadAllLines(path)
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(line =>
                {
                    var p = SplitCsvLine(line);
                    return new Movie
                    {
                        Id = p[0],
                        Title = p[1],
                        Genre = p[2],
                        DurationMinutes = int.Parse(p[3]),
                        AgeRating = p.Length > 4 ? p[4] : "PG-13"
                    };
                })
                .ToList();
        }

        public void SaveMovies(IEnumerable<Movie> movies)
        {
            var lines = new List<string> { "Id,Title,Genre,DurationMinutes,AgeRating" };
            lines.AddRange(movies.Select(m =>
                $"{Escape(m.Id)},{Escape(m.Title)},{Escape(m.Genre)},{m.DurationMinutes},{Escape(m.AgeRating)}"));
            File.WriteAllLines(PathFor("movies.csv"), lines);
        }

        public List<Screening> LoadScreenings()
        {
            var screeningsPath = PathFor("screenings.csv");
            if (!File.Exists(screeningsPath)) return new();

            var seatsByScreening = new Dictionary<string, List<Seat>>();
            var seatsPath = PathFor("seats.csv");
            if (File.Exists(seatsPath))
            {
                foreach (var line in File.ReadAllLines(seatsPath).Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)))
                {
                    var p = SplitCsvLine(line);
                    string screeningId = p[0];
                    var seat = new Seat
                    {
                        Row = int.Parse(p[1]),
                        Number = int.Parse(p[2]),
                        IsOccupied = bool.Parse(p[3]),
                        TicketCode = p.Length > 4 && !string.IsNullOrEmpty(p[4]) ? p[4] : null
                    };

                    if (!seatsByScreening.TryGetValue(screeningId, out var list))
                    {
                        list = new List<Seat>();
                        seatsByScreening[screeningId] = list;
                    }
                    list.Add(seat);
                }
            }

            return File.ReadAllLines(screeningsPath)
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(line =>
                {
                    var p = SplitCsvLine(line);
                    string id = p[0];
                    return new Screening
                    {
                        Id = id,
                        MovieId = p[1],
                        MovieTitle = p[2],
                        HallName = p[3],
                        StartTime = DateTime.Parse(p[4], null, DateTimeStyles.RoundtripKind),
                        BasePrice = decimal.Parse(p[5], CultureInfo.InvariantCulture),
                        Seats = seatsByScreening.TryGetValue(id, out var seats) ? seats : new()
                    };
                })
                .ToList();
        }

        public void SaveScreeningsAndSeats(IEnumerable<Screening> screenings)
        {
            var screeningLines = new List<string> { "Id,MovieId,MovieTitle,HallName,StartTime,BasePrice" };
            var seatLines = new List<string> { "ScreeningId,Row,Number,IsOccupied,TicketCode" };

            foreach (var s in screenings)
            {
                screeningLines.Add(
                    $"{Escape(s.Id)},{Escape(s.MovieId)},{Escape(s.MovieTitle)},{Escape(s.HallName)},{s.StartTime:O},{s.BasePrice.ToString(CultureInfo.InvariantCulture)}");

                seatLines.AddRange(s.Seats.Select(seat =>
                    $"{Escape(s.Id)},{seat.Row},{seat.Number},{seat.IsOccupied},{Escape(seat.TicketCode ?? string.Empty)}"));
            }

            File.WriteAllLines(PathFor("screenings.csv"), screeningLines);
            File.WriteAllLines(PathFor("seats.csv"), seatLines);
        }

        public List<Booking> LoadBookings()
        {
            var path = PathFor("bookings.csv");
            if (!File.Exists(path)) return new();

            return File.ReadAllLines(path)
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(line =>
                {
                    var p = SplitCsvLine(line);
                    return new Booking
                    {
                        Id = p[0],
                        TicketCode = p[1],
                        Username = p[2],
                        UserEmail = p[3],
                        ScreeningId = p[4],
                        MovieTitle = p[5],
                        ScreeningTime = DateTime.Parse(p[6], null, DateTimeStyles.RoundtripKind),
                        SeatCode = p[7],
                        Price = decimal.Parse(p[8], CultureInfo.InvariantCulture),
                        Status = Enum.Parse<Booking.BookingStatus>(p[9]),
                        CreatedAt = DateTime.Parse(p[10], null, DateTimeStyles.RoundtripKind)
                    };
                })
                .ToList();
        }

        public void SaveBookings(IEnumerable<Booking> bookings)
        {
            var lines = new List<string>
        {
            "Id,TicketCode,Username,UserEmail,ScreeningId,MovieTitle,ScreeningTime,SeatCode,Price,Status,CreatedAt"
        };

            lines.AddRange(bookings.Select(b =>
                $"{Escape(b.Id)},{Escape(b.TicketCode)},{Escape(b.Username)},{Escape(b.UserEmail)}," +
                $"{Escape(b.ScreeningId)},{Escape(b.MovieTitle)},{b.ScreeningTime:O},{Escape(b.SeatCode)}," +
                $"{b.Price.ToString(CultureInfo.InvariantCulture)},{b.Status},{b.CreatedAt:O}"));

            File.WriteAllLines(PathFor("bookings.csv"), lines);
        }

        public List<Ticket> LoadTickets()
        {
            var path = PathFor("tickets.csv");
            if (!File.Exists(path)) return new();

            return File.ReadAllLines(path)
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(line =>
                {
                    var p = SplitCsvLine(line);
                    Ticket ticket = p[3].Equals("VIP", StringComparison.OrdinalIgnoreCase)
                        ? new VipTicket { Id = p[0] }
                        : new StandardTicket { Id = p[0] };

                    ticket.BookingId = p[1];
                    ticket.Code = p[2];
                    ticket.Price = decimal.Parse(p[4], CultureInfo.InvariantCulture);
                    return ticket;
                })
                .ToList();
        }

        public void SaveTickets(IEnumerable<Ticket> tickets)
        {
            var lines = new List<string> { "Id,BookingId,Code,TicketType,Price,PurchasedAt" };
            lines.AddRange(tickets.Select(t =>
                $"{Escape(t.Id)},{Escape(t.BookingId)},{Escape(t.Code)},{t.TicketType},{t.Price.ToString(CultureInfo.InvariantCulture)},{t.PurchasedAt:O}"));
            File.WriteAllLines(PathFor("tickets.csv"), lines);
        }

        private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            result.Add(current.ToString());
            return result.ToArray();
        }
    }

