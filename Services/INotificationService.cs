namespace ApiDemo.Services;

public interface INotificationService : INotificationSender
{
    Task SendToUsersAsync(
        IEnumerable<int> recipientUserIds,
        string title,
        string message,
        string type,
        int? relatedRequestId = null,
        string? redirectUrl = null);
}
