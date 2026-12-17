namespace TixHub.Application.Common.Interfaces;

public sealed record EmailMessage(
    string To,
    string Subject,
    string Body,
    string? AttachmentPath = null);

public sealed record SmsMessage(string To, string Body);

public interface IMessagingProvider
{
    Task SendEmailAsync(EmailMessage message, CancellationToken ct);
    Task SendSmsAsync(SmsMessage message, CancellationToken ct);
}
