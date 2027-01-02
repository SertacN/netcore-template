using System.Net;
using System.Net.Http.Json;
using App.Application.Features.Reminders.Commands;
using App.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace App.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class RemindersTests(ApiFactory api)
{
    [Fact]
    public async Task Someone_elses_reminder_does_not_exist_for_you()
    {
        var (owner, _) = await api.SignUpAsync();
        var (stranger, _) = await api.SignUpAsync();
        var url = $"/api/v1/reminders/{await CreateAsync(owner, "Mine")}";

        // 404, not 403: the answer must not reveal that the id is real.
        await (await stranger.GetAsync(url)).ShouldFailAsync(HttpStatusCode.NotFound, "reminder_not_found");
        await (await stranger.PatchAsJsonAsync(url, new { title = "Yours" }))
            .ShouldFailAsync(HttpStatusCode.NotFound, "reminder_not_found");
        await (await stranger.DeleteAsync(url)).ShouldFailAsync(HttpStatusCode.NotFound, "reminder_not_found");

        Assert.Equal("Mine", (await (await owner.GetAsync(url)).JsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_bad_request_names_the_wrong_fields()
    {
        var (client, _) = await api.SignUpAsync();

        var response = await client.PostAsJsonAsync("/api/v1/reminders", new { title = "" });

        await response.ShouldFailAsync(HttpStatusCode.BadRequest, "validation_error");
        var errors = (await response.JsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("title", out _));
        Assert.True(errors.TryGetProperty("remindAt", out _));
    }

    [Fact]
    public async Task A_due_reminder_becomes_a_notification_once()
    {
        var (client, user) = await api.SignUpAsync();
        var id = await CreateAsync(client, "Call the doctor");
        await api.WithDbAsync(db => db.Reminders.Where(r => r.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RemindAt, DateTime.UtcNow.AddMinutes(-1))));

        // What DueReminderDispatcher does every 30 seconds. Twice: the second run must find nothing.
        await api.SendAsync(new DispatchDueRemindersCommand(100));
        await api.SendAsync(new DispatchDueRemindersCommand(100));
        await api.RunJobsAsync();

        var reminder = await (await client.GetAsync($"/api/v1/reminders/{id}")).JsonAsync();
        Assert.Equal("triggered", reminder.GetProperty("status").GetString());
        var sources = await api.WithDbAsync(db =>
            db.Notifications.Where(n => n.UserId == user.Id).Select(n => n.SourceId).ToListAsync());
        Assert.Equal([id], sources);
    }

    [Fact]
    public async Task A_guests_reminders_move_into_the_account_on_login()
    {
        var (_, user) = await api.SignUpAsync();
        var client = api.NewClient();
        (await client.PostAsync("/api/v1/auth/guest", null)).EnsureSuccessStatusCode();
        var id = await CreateAsync(client, "Made as a guest");

        (await client.PostAsJsonAsync("/api/v1/auth/login", new { email = user.Email, password = ApiFactory.Password }))
            .EnsureSuccessStatusCode();

        (await client.GetAsync($"/api/v1/reminders/{id}")).EnsureSuccessStatusCode();
    }

    private static async Task<Guid> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/v1/reminders",
            new { title, remindAt = DateTimeOffset.UtcNow.AddHours(1) });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }
}