namespace App.Domain.Reminders;

public enum ReminderStatus
{
    Pending,   // waiting for RemindAt
    Triggered, // its time came and the dispatcher handed it to delivery (not proof it reached anyone)
    Done,      // the user marked it as done
}