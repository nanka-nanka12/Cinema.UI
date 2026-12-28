using Cinema.Application.Services.Interfaces;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace Cinema.Application.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly string _smtpHost;
    private readonly int _smtpPort;
    private readonly string _senderEmail;
    private readonly string _senderPassword;
    private readonly bool _enableSending;
    private readonly Action<string, string, string>? _logAction;

    public EmailService(
        string? smtpHost = null,
        int? smtpPort = null,
        string? senderEmail = null,
        string? senderPassword = null,
        bool? enableSending = null,
        Action<string, string, string>? logAction = null)
    {
        _smtpHost = smtpHost ?? Environment.GetEnvironmentVariable("CINEMA_SMTP_HOST") ?? "smtp.gmail.com";
        if (smtpPort.HasValue)
            _smtpPort = smtpPort.Value;
        else if (int.TryParse(Environment.GetEnvironmentVariable("CINEMA_SMTP_PORT"), out var port))
            _smtpPort = port;
        else
            _smtpPort = 587;
        _senderEmail = senderEmail ?? Environment.GetEnvironmentVariable("CINEMA_SMTP_EMAIL") ?? string.Empty;
        _senderPassword = senderPassword ?? Environment.GetEnvironmentVariable("CINEMA_SMTP_PASSWORD") ?? string.Empty;
        _enableSending = enableSending ?? bool.TryParse(Environment.GetEnvironmentVariable("CINEMA_SMTP_ENABLED"), out var enabled) && enabled;
        _logAction = logAction;
    }

    public void SendEmail(string to, string subject, string body) => SendMessage(to, subject, body, false);

    public void SendTicketConfirmation(string toEmail, string movieTitle, DateTime screeningTime,
        string hallName, string seatCode, decimal price, string ticketCode)
    {
        var body = new StringBuilder()
            .AppendLine("თქვენი ბილეთი წარმატებით გაფორმდა!")
            .AppendLine($"ფილმი: {movieTitle}")
            .AppendLine($"სეანსი: {screeningTime:yyyy-MM-dd HH:mm}")
            .AppendLine($"დარბაზი: {hallName}")
            .AppendLine($"ადგილი: {seatCode}")
            .AppendLine($"ფასი: {Math.Max(0m, price):0.00} ₾")
            .AppendLine($"ბილეთის კოდი: {ticketCode}")
            .ToString();

        SendMessage(toEmail, $"ბილეთის დადასტურება - {movieTitle}", body, false);
    }

    public void SendScreeningCancelledNotice(string toEmail, string movieTitle,
        DateTime screeningTime, string seatCode)
    {
        var body = $"სეანსი ({movieTitle}, {screeningTime:yyyy-MM-dd HH:mm}) გაუქმდა. " +
                   $"თქვენი ჯავშანი ადგილზე ({seatCode}) ავტომატურად გაუქმდა.";
        SendMessage(toEmail, $"სეანსი გაუქმდა - {movieTitle}", body, false);
    }

    private void SendMessage(string toEmail, string subject, string body, bool html)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
            return;

        if (!_enableSending)
        {
            _logAction?.Invoke(toEmail, "EMAIL_SKIPPED", subject);
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(_senderEmail) || string.IsNullOrWhiteSpace(_senderPassword))
                throw new InvalidOperationException("SMTP credentials are not configured.");

            using var client = new SmtpClient(_smtpHost, _smtpPort)
            {
                Credentials = new NetworkCredential(_senderEmail, _senderPassword),
                EnableSsl = true
            };
            using var mail = new MailMessage(_senderEmail, toEmail, subject, body) { IsBodyHtml = html };
            client.Send(mail);
            _logAction?.Invoke(toEmail, "EMAIL_SENT", subject);
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
        {
            _logAction?.Invoke(toEmail, "EMAIL_ERROR", ex.Message);
            throw;
        }
    }
}

