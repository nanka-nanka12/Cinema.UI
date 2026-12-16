using Cinema.Domain.Models;

namespace Cinema.UI.Menus
{
    public static class HallMapRenderer
    {
        public static void Render(Screening screening)
        {
            int free = screening.Seats.Count(s => !s.IsOccupied);
            int occupied = screening.Seats.Count(s => s.IsOccupied);
            int maxRow = screening.Seats.Count > 0 ? screening.Seats.Max(s => s.Row) : 0;

            Console.WriteLine($"\n=== {screening.MovieTitle} | {screening.HallName} | {screening.StartTime:yyyy-MM-dd HH:mm} ===");
            Console.WriteLine($"თავისუფალი: {free} | დაკავებული: {occupied} | ფასი: {screening.BasePrice:0.00} ₾");
            Console.WriteLine("              [ ე კ რ ა ნ ი ]\n");

            foreach (var row in screening.Seats.GroupBy(s => s.Row).OrderBy(g => g.Key))
            {
                Console.Write($"რიგი {row.Key}: ");
                foreach (var seat in row.OrderBy(s => s.Number))
                {
                    bool isVip = maxRow > 0 && seat.Row == maxRow;

                    if (seat.IsOccupied)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write($"[X:{seat.Number}] ");
                    }
                    else if (isVip)
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write($"[V:{seat.Number}] ");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write($"[O:{seat.Number}] ");
                    }

                    Console.ResetColor();
                }
                Console.WriteLine();
            }

            Console.WriteLine("\n[O] = თავისუფალი, [X] = დაკავებული, [V] = VIP თავისუფალი");
        }
    }
}
