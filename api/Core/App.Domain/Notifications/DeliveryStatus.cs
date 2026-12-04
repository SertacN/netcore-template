namespace App.Domain.Notifications;

public enum DeliveryStatus
{
    Pending,
    Sent, // the channel's service accepted it (not proof that someone read it)
    Failed, // the last attempt failed; LastError says why
}