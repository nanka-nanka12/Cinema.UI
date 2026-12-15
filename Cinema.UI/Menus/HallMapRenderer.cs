using Cinema.Domain.Models;

namespace Cinema.UI.Menus
{
    internal class HallMapRenderer
    {
        public static class HalllMapRenderer
        {
            public static void Render(Screening screening)
            {
                int free = screening.Seats.Count(s => !s.IsOccupied);
                int occupied = screening.Seats.Count(s => s.IsOccupied);

                Console.WriteLine($"\n=== {screening.MovieTitle} | {screening.HallName} | {screening.StartTime:yyyy-MM-dd HH:mm} ===");
                Console.WriteLine($"თავისუფალი: {free} | დაკავებული: {occupied} | ფასი: {screening.BasePrice:0.00} ₾");
                Console.WriteLine("              [ ე კ რ ა ნ ი ]\n");

                foreach (var row in screening.Seats.GroupBy(s => s.Row).OrderBy(g => g.Key))
                {
                    Console.Write($"რიგი {row.Key}: ");
                    foreach (var seat in row.OrderBy(s => s.Number))
                    {
                        Console.ForegroundColor = seat.IsOccupied ? ConsoleColor.Red : ConsoleColor.Green;
                        Console.Write(seat.IsOccupied ? $"[X:{seat.Number}] " : $"[O:{seat.Number}] ");
                        Console.ResetColor();
                    }
                    Console.WriteLine();
                }
                Console.WriteLine("\n[O] = თავისუფალი, [X] = დაკავებული");
            }
        }
    }
}
