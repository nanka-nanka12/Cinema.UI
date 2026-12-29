

    using Cinema.Domain.Models;
    using global::Cinema.Domain.Models;
    using System.Globalization;
    using System.Text;

    namespace Cinema.Infrastructure.Repositories;

    public class CsvCinemaStorage
    {
        private readonly string _dataDir;

        public CsvCinemaStorage(string? dataDir = null)
        {
            _dataDir = dataDir ?? Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..",
                "Cinema.Infrastructure", "Data"));
            Directory.CreateDirectory(_dataDir);
        }

        private string PathFor(string fileName) => Path.Combine(_dataDir, fileName);

        private static string[] RequireFields(string line, string fileName, int minimumFields)
        {
            var fields = SplitCsvLine(line);
            if (fields.Length < minimumFields)
                throw new InvalidDataException($"დაზიანებული ჩანაწერი ფაილში '{fileName}': {line}");
            return fields;
        }

        private static int ParseInt(string value, string field) =>
            int.TryParse(value, out var result)
                ? result
                : throw new InvalidDataException($"არასწორი რიცხვი ველში '{field}': {value}");

        private static decimal ParseDecimal(string value, string field) =>
            decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
                ? result
                : throw new InvalidDataException($"არასწორი ფასი ველში '{field}': {value}");

        private static DateTime ParseDate(string value, string field) =>
            DateTime.TryParse(value, null, DateTimeStyles.RoundtripKind, out var result)
                ? result
                : throw new InvalidDataException($"არასწორი თარიღი ველში '{field}': {value}");

        public List<Movie> LoadMovies()
        {
            var path = PathFor("movies.csv");
            if (!File.Exists(path)) return new();

            return File.ReadAllLines(path)
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(line =>
                {
                    var p = RequireFields(line, "movies.csv", 4);
                    return new Movie
                    {
                        Id = p[0],
                        Title = p[1],
                        Genre = p[2],
                        DurationMinutes = ParseInt(p[3], "DurationMinutes"),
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
                    var p = RequireFields(line, "seats.csv", 4);
                    string screeningId = p[0];
                    var seat = new Seat
                    {
                        Row = ParseInt(p[1], "Row"),
                        Number = ParseInt(p[2], "Number")
                    };
                    if (!bool.TryParse(p[3], out var occupied))
                        throw new InvalidDataException($"არასწორი მნიშვნელობა ველში 'IsOccupied': {p[3]}");
                    if (occupied)
                        seat.Book(p.Length > 4 && !string.IsNullOrWhiteSpace(p[4]) ? p[4] : $"RESTORED-{screeningId}-{seat.Code}");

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
                    var p = RequireFields(line, "screenings.csv", 6);
                    string id = p[0];
                    return new Screening
                    {
                        Id = id,
                        MovieId = p[1],
                        MovieTitle = p[2],
                        HallName = p[3],
                        StartTime = ParseDate(p[4], "StartTime"),
                        BasePrice = ParseDecimal(p[5], "BasePrice"),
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
                    var p = RequireFields(line, "bookings.csv", 10);
                    return new Booking
                    {
                        Id = p[0],
                        TicketCode = p[1],
                        Username = p[2],
                        UserEmail = p[3],
                        ScreeningId = p[4],
                        MovieTitle = p[5],
                        ScreeningTime = ParseDate(p[6], "ScreeningTime"),
                        SeatCode = p[7],
                        Price = ParseDecimal(p[8], "Price"),
                        Status = Enum.TryParse<Booking.BookingStatus>(p[9], out var status)
                            ? status
                            : throw new InvalidDataException($"არასწორი სტატუსი: {p[9]}"),
                        CreatedAt = ParseDate(p[10], "CreatedAt")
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

