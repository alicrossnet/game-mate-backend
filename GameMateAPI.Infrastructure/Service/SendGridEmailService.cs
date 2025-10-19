using GameMateAPI.Shared.Configuration;
using Azure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;
namespace GameMateAPI.Infrastructure.Service;

public class SendGridEmailService(IOptions<SendGridSettings> sendGridConfig, ILogger<SendGridEmailService> logger)
{
    private readonly SendGridSettings _sendGridConfig = sendGridConfig.Value;

    public async Task SendEmailAsync(string recipient, string subject, string htmlBody)
    {
        try
        {
            // Initialize client once per call (fine since it's lightweight)
            var sendGridClient = new SendGridClient(_sendGridConfig.ApiKey);

            var from = new EmailAddress(_sendGridConfig.SenderEmail);
            var to = new EmailAddress(recipient);

            var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent: string.Empty, htmlContent: htmlBody);

            var response = await sendGridClient.SendEmailAsync(msg);

            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation("Email sent successfully to {Recipient} with subject '{Subject}'. StatusCode: {StatusCode}",
                    recipient, subject, response.StatusCode);
            }
            else
            {
                var responseBody = await response.Body.ReadAsStringAsync();
                logger.LogWarning("Failed to send email to {Recipient}. StatusCode: {StatusCode}. Response: {ResponseBody}",
                    recipient, response.StatusCode, responseBody);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error occurred while sending email to {Recipient}. Message: {Message}",recipient, ex.Message);
            throw;
        }
    }
}
