using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{

    public abstract class Ticket
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpper();
        public string BookingId { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
        public abstract string TicketType { get; }

        public virtual decimal CalculatePrice() => Math.Max(0m, Price);

        public virtual string PrintTicket() =>
            $"{TicketType} ticket | Code: {Code} | Price: {CalculatePrice():0.00} | Purchased: {PurchasedAt:g}";
    }
}

