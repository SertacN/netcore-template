namespace App.Domain.Common;

public static class SoftDelete
{
    // How long a deleted row waits in the trash before it is deleted for good.
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);
}