using System.Text.Json.Serialization;

namespace Cinema.Domain.Models
{
    public class Seat
    {

        public int Row { get; set; }
        public int Number { get; set; }
        [JsonInclude]
        public bool IsOccupied { get; private set; }

        [JsonInclude]
        public string? TicketCode { get; private set; }
        public string Code => $"R{Row}S{Number}";

        public void Book(string ticketCode)
        {
            if (IsOccupied)
                throw new InvalidOperationException($"ადგილი {Code} უკვე დაკავებულია.");
            if (string.IsNullOrWhiteSpace(ticketCode))
                throw new ArgumentException("ბილეთის კოდი სავალდებულოა.", nameof(ticketCode));

            IsOccupied = true;
            TicketCode = ticketCode;
        }

        public void Cancel()
        {
            IsOccupied = false;
            TicketCode = null;
        }
    }
}

