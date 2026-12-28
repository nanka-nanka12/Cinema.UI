using Cinema.Application.Services.Implementations;
using Cinema.Application.Services.Interfaces;
using Cinema.Domain.Interfaces;
using Cinema.Infrastructure.Repositories;
using Cinema.UI.Menus;

//solid

namespace Cinema.UI
{
	internal class Program
	{
		static void Main(string[] args)
		{
			LogRepository logRepository = new LogRepository();
			Action<string, string, string> log = (user, category, message) =>
				logRepository.Log($"[{category}] User={user} {message}");

			IUserRepository	userRepository = new UserRespository();
			IEmailService emailSevrice = new EmailService(logAction: log);

			IUserService userService = new UserService(userRepository, emailSevrice, log);

			MainMenu menu = new MainMenu(userService, logRepository);

			menu.Show();

		}
	}
}
