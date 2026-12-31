using System.Net;

namespace Task5.Services;

public class EmailWorker(
    EmailQueue queue, IHttpClientFactory http, IConfiguration config, ILogger<EmailWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(message, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not send the e-mail to {Email}", message.To);
            }
        }
    }

    private async Task SendAsync(EmailMessage message, CancellationToken token)
    {
        var apiKey = config["Email:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            logger.LogWarning("Confirmation link for {Email}: {Link}", message.To, message.Link);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = "User Management", email = config["Email:From"] },
            to = new[] { new { email = message.To } },
            subject = "Confirm your e-mail",
            htmlContent = $"<p>Hello, {WebUtility.HtmlEncode(message.Name)}!</p>" +
                          $"<p><a href=\"{WebUtility.HtmlEncode(message.Link)}\">Confirm your e-mail</a></p>"
        });

        using var response = await http.CreateClient().SendAsync(request, token);
        var answer = await response.Content.ReadAsStringAsync(token);
        logger.LogWarning("Brevo answered {Status} for {Email}: {Answer}",
            (int)response.StatusCode, message.To, answer);
    }
}