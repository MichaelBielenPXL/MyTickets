using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyTickets.Api.Data;
using MyTickets.Api.Services;
using MyTickets.Api.Services.Email;

namespace MyTickets.Tests;

/// <summary>The background worker outlives whatever goes wrong in one round; only shutting down ends it.</summary>
public class PaymentExpiryWorkerTests : IDisposable
{
    /// <summary>A clock that can time out, standing in for anything in a round that does.</summary>
    private class Clock : TimeProvider
    {
        public volatile bool TimesOut;
        public int Timeouts;
        public override DateTimeOffset GetUtcNow()
        {
            if (!TimesOut) return base.GetUtcNow();
            Interlocked.Increment(ref Timeouts);
            throw new TaskCanceledException("timeout");
        }
    }

    private class Mail(IEmailSender real) : IEmailSender
    {
        public bool TimesOut;
        public Task SendAsync(EmailMessage message, CancellationToken ct = default) =>
            TimesOut ? throw new TaskCanceledException("timeout") : real.SendAsync(message, ct);
    }

    private class WorkerApp : TestApp
    {
        public Clock Clock { get; } = new();
        public Mail Mail { get; }
        public WorkerApp() => Mail = new Mail(Emails);
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(s => { s.AddSingleton<TimeProvider>(Clock); s.AddSingleton<IEmailSender>(Mail); });
        }
    }

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly WorkerApp _app = new();
    public void Dispose() => _app.Dispose();

    private PaymentExpiryWorker Worker()
    {
        var worker = ActivatorUtilities.CreateInstance<PaymentExpiryWorker>(_app.Services);
        worker.Interval = TimeSpan.FromMilliseconds(20);
        return worker;
    }

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        var end = DateTime.UtcNow + Patience;
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < end, "It never happened.");
            await Task.Delay(20);
        }
    }

    private async Task<T> InAsync<T>(ShopSetup shop, Func<AppDbContext, Task<T>> work)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        var tenant = await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.AsNoTracking().FirstAsync(t => t.Slug == shop.Slug);
        await using var inside = await _app.Services.GetRequiredService<TenantScopes>().OpenAsync(tenant.ToOrganisation());
        return await work(inside.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Gives the worker something to do at this organisation, and waits until it did.</summary>
    private async Task WorksAsync(ShopSetup shop)
    {
        var id = Guid.NewGuid();
        await InAsync(shop, async db =>
        {
            var now = DateTime.UtcNow;
            db.Payments.Add(new Payment { Id = id, UserId = await db.Users.Select(u => u.Id).FirstAsync(), OrganisationId = shop.OrganisationId,
                AmountCents = 100, Purpose = PaymentPurpose.TopUp, Provider = TestCheckout.ProviderName, Status = PaymentStatus.Pending, CreatedAt = now.AddHours(-1) });
            return await db.SaveChangesAsync();
        });
        await UntilAsync(() => InAsync(shop, db => db.Payments.AnyAsync(p => p.Id == id && p.Status == PaymentStatus.Failed)));
    }

    [Fact]
    public async Task A_timeout_in_one_round_does_not_end_it()
    {
        var shop = await _app.NewShopAsync();
        using var worker = Worker();
        await worker.StartAsync(default);
        await WorksAsync(shop);

        _app.Clock.TimesOut = true;
        await UntilAsync(() => Task.FromResult(_app.Clock.Timeouts >= 3 || worker.ExecuteTask!.IsCompleted));
        _app.Clock.TimesOut = false;

        await WorksAsync(shop);
        await worker.StopAsync(default);
    }

    [Fact]
    public async Task Not_being_able_to_read_the_organisations_does_not_end_it()
    {
        var shop = await _app.NewShopAsync();
        using var worker = Worker();
        await worker.StartAsync(default);
        await WorksAsync(shop);

        await RenameTenantsAsync("Tenants", "Away");
        await Task.Delay(500);
        await RenameTenantsAsync("Away", "Tenants");

        await WorksAsync(shop);
        await worker.StopAsync(default);
    }

    private async Task RenameTenantsAsync(string from, string to)
    {
        await using var connection = new SqliteConnection(_app.Services.GetRequiredService<TenantDatabases>().PlatformConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER TABLE {from} RENAME TO {to}";
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Shutting_down_ends_it()
    {
        var shop = await _app.NewShopAsync();
        using var worker = Worker();
        await worker.StartAsync(default);
        await WorksAsync(shop);
        await worker.StopAsync(default).WaitAsync(Patience);
        Assert.True(worker.ExecuteTask!.IsCompleted);
    }

    [Fact]
    public async Task A_ticket_email_that_times_out_is_tried_again_and_the_buyer_keeps_their_order()
    {
        var shop = await _app.NewShopAsync(priceCents: 0);
        var buyer = await _app.NewBuyerAsync(shop);
        var email = (await buyer.GetOkAsync("/api/auth/me")).Str("email");

        _app.Mail.TimesOut = true;
        await buyer.PostOkAsync($"{shop.Url}/events/{shop.EventId}/order", new { items = new[] { new { ticketTypeId = shop.TicketTypeId, quantity = 1 } } });
        Assert.Empty(_app.Emails.To(email));
        Assert.NotNull(await InAsync(shop, db => db.Outbox.Where(m => m.ProcessedAt == null).Select(m => m.LastError).SingleAsync()));

        _app.Mail.TimesOut = false;
        await InAsync(shop, db => db.Outbox.Where(m => m.ProcessedAt == null).ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptAt, DateTime.UtcNow.AddMinutes(-1))));
        using var worker = Worker();
        await worker.StartAsync(default);
        await UntilAsync(() => Task.FromResult(_app.Emails.To(email).Count == 1));
        await worker.StopAsync(default);
    }
}
