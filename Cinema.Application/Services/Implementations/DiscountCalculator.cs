using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Application.Services.Implementations
{
   
    public static class DiscountCalculator
    {
        public static decimal ApplyDiscount(decimal basePrice, string? promoCode)
        {
            decimal safeBasePrice = Math.Max(0m, basePrice);

            if (string.IsNullOrWhiteSpace(promoCode))
                return Math.Round(safeBasePrice, 2);

            string code = promoCode.Trim().ToUpperInvariant();

            decimal discountedPrice = code switch
            {
                "STUDENT10" => safeBasePrice * 0.90m,
                "STUDENT20" => safeBasePrice * 0.80m,
                "PROMO5" => safeBasePrice - 5m,
                "FREE100" => 0m,
                _ => safeBasePrice
            };

            return Math.Round(Math.Max(0m, discountedPrice), 2);
        }
    }
}
