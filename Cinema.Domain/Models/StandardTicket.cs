using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    
        public class StandardTicket : Ticket
        {
            public override string TicketType => "Standard";

            public override decimal CalculatePrice() => Math.Max(0m, Price);

            public override string PrintTicket() =>
                $"Standard ticket | Code: {Code} | Price: {CalculatePrice():0.00}";
        }
    }

