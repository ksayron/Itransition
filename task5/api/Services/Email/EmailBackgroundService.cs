using Microsoft.AspNetCore.WebUtilities;
using MimeKit;
using System.Text;

namespace Task5.Services.Email;

public sealed class EmailBackgroundService(IServiceScopeFactory scopes, IMailTransport transport,
    IConfiguration config, ILogger<EmailBackgroundService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(Math.Max(1, config.GetValue("Mail:PollSeconds", 5)));
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessBatch(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError("Mail queue unavailable ({Error})", ex.GetType().Name); }
            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task ProcessBatch(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var pending = await db.EmailOutbox.Where(m => m.SentAt == null && m.CancelledAt == null &&
            m.NextAttemptAt <= DateTime.UtcNow).OrderBy(m => m.NextAttemptAt).Take(20).ToListAsync(ct);

        foreach (var item in pending)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == item.UserId, ct);
            if (user == null) continue;
            var reset = item.Kind == MailKind.Reset;
            var expiredReset = !user.EmailConfirmed || user.SecurityStamp != item.SecurityStamp ||
                item.CreatedAt < DateTime.UtcNow.AddHours(-1);
            if (reset ? expiredReset : user.EmailConfirmed)
            {
                item.CancelledAt = DateTime.UtcNow;
            }
            else
            {
                item.Attempts++;
                try
                {
                    var token = reset ? await users.GeneratePasswordResetTokenAsync(user)
                                      : await users.GenerateEmailConfirmationTokenAsync(user);
                    using var message = CreateMessage(user, token, reset);
                    await transport.Send(message, ct);
                    item.SentAt = DateTime.UtcNow;
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    item.NextAttemptAt = DateTime.UtcNow.AddSeconds(5 * Math.Pow(2, Math.Min(item.Attempts, 6)));
                    log.LogWarning("Delivery {Id}, attempt {Attempt} failed ({Error}). Retrying at {Next}",
                        item.Id, item.Attempts, ex.GetType().Name, item.NextAttemptAt);
                }
            }
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { db.Entry(item).State = EntityState.Detached; }
        }
    }

    private MimeMessage CreateMessage(ApplicationUser user, string token, bool reset)
    {
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var page = reset ? "reset-password" : "confirm-email";
        var link = $"{config["PublicOrigin"]!.TrimEnd('/')}/{page}?userId={user.Id}&code={code}";
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Task 5", config["Gmail:Address"] ?? "local@example.test"));
        message.To.Add(new MailboxAddress(user.Name, user.Email!));
        message.Subject = reset ? "Reset your password" : "Confirm your email";
        message.Body = new TextPart("plain")
        {
            Text = $"{message.Subject}\n\n{link}\n\nIf you didn't request this, you can ignore this email.",
            ContentTransferEncoding = ContentEncoding.SevenBit
        };
        return message;
    }
}
