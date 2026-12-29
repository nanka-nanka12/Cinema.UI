using Cinema.Application.Services.Interfaces;
using Cinema.Domain.Interfaces;
using Cinema.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

//DI

namespace Cinema.Application.Services.Implementations
{
	public class UserService  : IUserService
	{

		private readonly IUserRepository _userRepository;
		private readonly IEmailService _emailService;
        private readonly Action<string, string, string>? _logAction;

		public UserService(IUserRepository userRepository, IEmailService emailService,
            Action<string, string, string>? logAction = null)
		{
			_userRepository = userRepository;
			_emailService = emailService;
            _logAction = logAction;
		}

		public void RegisterUser(User user)
		{
            if (user is null) throw new ArgumentNullException(nameof(user));
            user.UserName = user.UserName?.Trim();
            user.Email = user.Email?.Trim();
            if (string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Email))
                throw new ArgumentException("მომხმარებლის სახელი და ელფოსტა სავალდებულოა.");
            if (string.IsNullOrWhiteSpace(user.Password))
                throw new ArgumentException("პაროლი ცარიელი ვერ olacak.");
            if (!new System.Net.Mail.MailAddress(user.Email).Address.Equals(user.Email.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("ელფოსტის ფორმატი არასწორია.");
            if (_userRepository.GetUserByEmail(user.Email) != null)
                throw new InvalidOperationException("ამ ელფოსტით მომხმარებელი უკვე არსებობს.");
            if (_userRepository.GetUserByUserName(user.UserName) != null)
                throw new InvalidOperationException("ეს მომხმარებლის სახელი უკვე დაკავებულია.");

            try
            {
                _userRepository.AddUser(user);
                _emailService.SendEmail(user.Email, "Welcome to the Cinema Application",
                    $"თქვენი ვერიფიკაციის კოდია: {user.VerificationCode}");
                _logAction?.Invoke(user.UserName, "REGISTRATION", user.Email);
            }
            catch (Exception ex)
            {
                _logAction?.Invoke(user.UserName, "ERROR", $"Registration failed: {ex.Message}");
                throw;
            }
		}


		public void LogInUser(string email, string password)
		{
            try
            {
                var user = _userRepository.GetUserByEmail(email)
                    ?? throw new InvalidOperationException("მომხმარებელი ვერ მოიძებნა.");
                if (!user.IsVerified) throw new InvalidOperationException("ჯერ საჭიროა ელფოსტის ვერიფიკაცია.");
                if (string.IsNullOrWhiteSpace(password) || !BCrypt.Net.BCrypt.Verify(password, user.Password))
                    throw new UnauthorizedAccessException("ელფოსტა ან პაროლი არასწორია.");
                _logAction?.Invoke(email, "LOGIN", "Successful login");
            }
            catch (Exception ex)
            {
                _logAction?.Invoke(email, "ERROR", $"Login failed: {ex.Message}");
                throw;
            }
		}


		public void UpdateUser(User user)
		{
			_userRepository.UpdateUser(user);
		}

		public User GetUserByEmail(string email)
		{
			return _userRepository.GetUserByEmail(email);
		}
	}
}
