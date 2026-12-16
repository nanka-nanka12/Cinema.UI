using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    
        public class StandardTicket : Ticket
        {
            public override string TicketType => "Standard";
        }
    }

