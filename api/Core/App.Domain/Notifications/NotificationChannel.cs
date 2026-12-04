namespace App.Domain.Notifications;

public enum NotificationChannel
{
    Realtime, // SignalR: the user's open tabs and apps
    Push, // the user's phones, through FCM / APNs / Expo...
    Email,
}