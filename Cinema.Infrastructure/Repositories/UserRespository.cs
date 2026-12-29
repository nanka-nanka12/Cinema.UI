
using Cinema.Domain.Interfaces;
using Cinema.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Infrastructure.Repositories
{
	public class UserRespository : IUserRepository
	{

        //private readonly string _path;
        private readonly string _path = Path.GetFullPath(Path.Combine(

     AppContext.BaseDirectory, "..", "..", "..", "..", "Cinema.Infrastructure", "Data", "User.txt"));
		public UserRespository(string? path = null)

		{
			if (!string.IsNullOrWhiteSpace(path))
				_path = Path.GetFullPath(path);

			string? directory = Path.GetDirectoryName(_path);
			if (!string.IsNullOrWhiteSpace(directory))
				Directory.CreateDirectory(directory);
			if (!File.Exists(_path))
				File.WriteAllText(_path, string.Empty);
		}


		public void AddUser(User user)
		{
			int maxId = GetAllUsers().Select(x => x.Id).DefaultIfEmpty(0).Max();
			user.Id = maxId + 1;
			File.AppendAllLines(_path, [user.ToString()]);
		}
		//return $"{Id}|{UserName}|{Email}|{Password}|{IsActive}|{VerificationCode}|{IsVerified}|{Role}";

		public List<User> GetAllUsers()
		{
			var users = new List<User>();
			foreach (var line in File.ReadAllLines(_path).Where(line => !string.IsNullOrWhiteSpace(line)))
			{
				var parts = line.Split('|');
				if (parts.Length != 8 || !int.TryParse(parts[0], out var id) ||
					!bool.TryParse(parts[4], out var active) || !bool.TryParse(parts[6], out var verified) ||
					!Enum.TryParse<UserRole>(parts[7], out var role))
					throw new InvalidDataException($"მომხმარებლის ჩანაწერი დაზიანებულია: {line}");

				users.Add(new User
				{
					Id = id,
					UserName = parts[1],
					Email = parts[2],
					Password = parts[3],
					IsActive = active,
					VerificationCode = parts[5],
					IsVerified = verified,
					Role = role
				});
			}
			return users;
		}

		public User  GetUserById(int id)
		{
			var users = GetAllUsers();
			return users.FirstOrDefault(u => u.Id == id);
		}
		public User GetUserByEmail(string email)
		{
			var users = GetAllUsers();
			return users.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
		}

		public User GetUserByUserName(string userName)
		{
			return GetAllUsers().FirstOrDefault(u =>
				string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));
		}



		public void UpdateUser(User user)
		{
			var users = GetAllUsers();

		

			var existingUser = users.FirstOrDefault(u => u.Id == user.Id);
			existingUser.UserName = user.UserName;
			existingUser.Email = user.Email;
			existingUser.Password = user.Password;
			existingUser.IsActive = user.IsActive;
			existingUser.VerificationCode = user.VerificationCode;
			existingUser.IsVerified = user.IsVerified;
			existingUser.Role = user.Role;

			
			File.WriteAllLines(_path, users.Select(u => u.ToString()));
		}

		public void DeleteUser(int id)
		{
			var users = GetAllUsers();
			var userToDelete = GetUserById(id);
			users.Remove(userToDelete);
			File.WriteAllLines(_path, users.Select(u => u.ToString()));
		}
	}
}
