using BLL.Exceptions;
using BLL.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace BLL.Services;

public class EmailService(IConfiguration configuration) : IEmailService
{
    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var s = configuration.GetSection("EmailSettings");

        var host     = s["Host"]      ?? throw new AppException("EmailSettings:Host manquant dans la configuration.");
        var port     = s["Port"]      ?? throw new AppException("EmailSettings:Port manquant dans la configuration.");
        var username = s["Username"]  ?? throw new AppException("EmailSettings:Username manquant dans la configuration.");
        var password = s["Password"]  ?? throw new AppException("EmailSettings:Password manquant dans la configuration.");
        var fromEmail = s["FromEmail"] ?? throw new AppException("EmailSettings:FromEmail manquant dans la configuration.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(s["FromName"], fromEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, int.Parse(port), SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(username, password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
