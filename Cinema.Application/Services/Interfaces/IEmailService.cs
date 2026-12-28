using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Application.Services.Interfaces
{
	public interface IEmailService
	{
		void SendEmail(string to, string subject, string body);
		void SendTicketConfirmation(string toEmail, string movieTitle, DateTime screeningTime,
			string hallName, string seatCode, decimal price, string ticketCode);
		void SendScreeningCancelledNotice(string toEmail, string movieTitle,
			DateTime screeningTime, string seatCode);
	}
}
