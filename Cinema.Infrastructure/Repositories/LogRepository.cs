using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace Cinema.Infrastructure.Repositories
{
	public class LogRepository
	{

		private readonly string logFilePath;

		public LogRepository(string? path = null)
		{
			logFilePath = path ?? Path.Combine(AppContext.BaseDirectory, "Data", "logs.txt");
			Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
		}

		static string GetLocalIpAdress()
		{
			var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
			foreach (var ip in host.AddressList)
			{
				if (ip.AddressFamily == AddressFamily.InterNetwork)
				{
					return ip.ToString();
				}
			}
			return "not femiliar network";
		}


		public void Log(string message)
		{
			try
			{
				string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {GetLocalIpAdress()} - {message}";
				File.AppendAllText(logFilePath, logMessage + Environment.NewLine, Encoding.UTF8);
			}
			catch
			{
				// Logging must never terminate a cinema operation.
			}
		}

	}
}
