using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    public class VipTicket : Ticket
    {
        public override string TicketType => "VIP";

        public override decimal CalculatePrice() => Math.Max(0m, Price);

        public override string PrintTicket() =>
            $"VIP ticket | Code: {Code} | Price: {CalculatePrice():0.00}";
    }
}
