using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
	public class User
	{
		public int Id { get; set; }
		public string UserName { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Password { get; set; } = string.Empty;

		public bool IsActive { get; set; }

		public string VerificationCode { get; set; } = string.Empty;
		public bool IsVerified { get; set; }

		public UserRole Role { get; set; } = UserRole.User;

		public virtual string DisplayMenu() => "Customer menu";

		public override string? ToString()
		{
			return $"{Id}|{UserName}|{Email}|{Password}|{IsActive}|{VerificationCode}|{IsVerified}|{Role}";
		}
	}


	public enum UserRole
	{
		Admin,
		User 
	}
}
