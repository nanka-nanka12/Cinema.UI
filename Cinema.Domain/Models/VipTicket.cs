using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    public class VipTicket : Ticket
    {
        public override string TicketType => "VIP";
    }
}
