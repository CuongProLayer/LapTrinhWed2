namespace ApiDemo.Services;

public interface INotificationSender
{
    Task SendToUserAsync(int userId, string title, string message, object? extraData = null);
    Task SendToRoleAsync(string role, string title, string message, object? extraData = null);
}
