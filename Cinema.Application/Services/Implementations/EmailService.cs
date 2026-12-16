using Cinema.Application.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace Cinema.Application.Services.Implementations
{
	public class EmailService : IEmailService
	{

		public void SendEmail(string to, string subject, string body)
		{
			SmtpClient client = new SmtpClient("smtp.gmail.com", 587);
			client.UseDefaultCredentials = false;
			client.Credentials = new NetworkCredential("stepacc210@gmail.com", "oyut xmuu ompb ilvj");
			client.EnableSsl = true;

			MailMessage mailMessage = new MailMessage();
			mailMessage.From = new MailAddress("stepacc210@gmail.com");
			mailMessage.To.Add(to);
			mailMessage.Subject = subject;
			mailMessage.Body = body;
			mailMessage.IsBodyHtml = true;

			client.Send(mailMessage);
		}

   
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _senderEmail;
        private readonly string _senderPassword;
        private readonly bool _enableSending;

        public EmailService(
            string smtpHost = "smtp.gmail.com",
            int smtpPort = 587,
            string senderEmail = "your-email@gmail.com",
            string senderPassword = "your-app-password",
            bool enableSending = false)
        {
            _smtpHost = smtpHost;
            _smtpPort = smtpPort;
            _senderEmail = senderEmail;
            _senderPassword = senderPassword;
            _enableSending = enableSending;
        }

        public void SendTicketConfirmation(
            string toEmail,
            string movieTitle,
            DateTime screeningTime,
            string hallName,
            string seatCode,
            decimal price,
            string ticketCode)
        {
            string subject = $"ბილეთის დადასტურება - {movieTitle} ({ticketCode})";

            var body = new StringBuilder();
            body.AppendLine("თქვენი ბილეთი წარმატებით გაფორმდა!");
            body.AppendLine($"ფილმი: {movieTitle}");
            body.AppendLine($"სეანსი: {screeningTime:yyyy-MM-dd HH:mm}");
            body.AppendLine($"დარბაზი: {hallName}");
            body.AppendLine($"ადგილი: {seatCode}");
            body.AppendLine($"ფასი: {price:0.00} ₾");
            body.AppendLine($"ბილეთის კოდი: {ticketCode}");

            SendMessage(toEmail, subject, body.ToString());
        }

        public void SendScreeningCancelledNotice(
            string toEmail,
            string movieTitle,
            DateTime screeningTime,
            string seatCode)
        {
            string subject = $"სეანსი გაუქმდა - {movieTitle}";
            string body = $"სეანსი ({movieTitle}, {screeningTime:yyyy-MM-dd HH:mm}) გაუქმდა. " +
                          $"თქვენი ჯავშანი ადგილზე ({seatCode}) ავტომატურად გაუქმდა.";

            SendMessage(toEmail, subject, body);
        }

        private void SendMessage(string toEmail, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                return;

            if (!_enableSending)
            {
                Console.WriteLine($"\n[SMTP შეტყობინება -> {toEmail}]\nთემა: {subject}\n{body}");
                return;
            }

            using var client = new SmtpClient(_smtpHost, _smtpPort)
            {
                Credentials = new NetworkCredential(_senderEmail, _senderPassword),
                EnableSsl = true
            };

            using var mail = new MailMessage(_senderEmail, toEmail, subject, body);
            client.Send(mail);
        }

    }

}

