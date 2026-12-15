using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    public class Seat
    {

        public int Row { get; set; }
        public int Number { get; set; }
        public bool IsOccupied { get; set; }
        public string? TicketCode { get; set; }
        public string Code => $"R{Row}S{Number}";
    }
}
}
