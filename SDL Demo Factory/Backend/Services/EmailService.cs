using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

public class EmailService(ILogger<EmailService> logger)
{
    private readonly string? _connection = Environment.GetEnvironmentVariable("ACS_CONNECTION_STRING");
    private readonly string? _sender = Environment.GetEnvironmentVariable("ACS_SENDER_ADDRESS");

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_connection) && !string.IsNullOrWhiteSpace(_sender);

    public async Task SendVerificationCodeAsync(string toEmail, string code)
    {
        if (!IsConfigured)
        {
            // Dev fallback: no email provider configured, log the code so flows can be tested.
            logger.LogWarning("Email not configured. Verification code for {Email}: {Code}", toEmail, code);
            return;
        }

        var subject = "Your Demo Factory verification code";
        var plain = $"Your verification code is {code}. It expires in 15 minutes.";
        var html =
            $"<div style='font-family:Segoe UI,Arial,sans-serif'>" +
            $"<h2>Demo Factory</h2><p>Your verification code is:</p>" +
            $"<p style='font-size:28px;font-weight:700;letter-spacing:4px'>{code}</p>" +
            $"<p>This code expires in 15 minutes. If you didn't request it, ignore this email.</p></div>";

        var client = new EmailClient(_connection);
        var message = new EmailMessage(
            senderAddress: _sender,
            recipientAddress: toEmail,
            content: new EmailContent(subject) { PlainText = plain, Html = html });

        try
        {
            await client.SendAsync(WaitUntil.Started, message);
            logger.LogInformation("Verification email sent to {Email}", toEmail);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send verification email to {Email}", toEmail);
            throw;
        }
    }
}
