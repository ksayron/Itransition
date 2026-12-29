using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Microsoft.AspNetCore.WebUtilities;
using MimeKit;

namespace Task5.Services.Email;

public interface IMailTransport
{
    Task Send(MimeMessage message, CancellationToken ct);
}

public sealed class PickupTransport(IConfiguration config) : IMailTransport
{
    public async Task Send(MimeMessage message, CancellationToken ct)
    {
        var folder = Directory.CreateDirectory(config["Mail:PickupDirectory"]!);
        var path = Path.Combine(folder.FullName, $"{Guid.NewGuid():N}.eml");
        await message.WriteToAsync(path + ".tmp", ct);
        File.Move(path + ".tmp", path);
    }
}

public sealed class GmailTransport : IMailTransport, IDisposable
{
    private readonly GmailService gmail;
    public GmailTransport(IConfiguration config)
    {
        string Required(string key) => !string.IsNullOrWhiteSpace(config["Gmail:" + key])
            ? config["Gmail:" + key]! : throw new InvalidOperationException($"Configure Gmail:{key}.");
        var flow = new GoogleAuthorizationCodeFlow(new()
        {
            ClientSecrets = new ClientSecrets { ClientId = Required("ClientId"), ClientSecret = Required("ClientSecret") },
            Scopes = [GmailService.Scope.GmailSend]
        });
        var credential = new UserCredential(flow, Required("Address"), new TokenResponse { RefreshToken = Required("RefreshToken") });
        gmail = new GmailService(new BaseClientService.Initializer { HttpClientInitializer = credential, ApplicationName = "Task 5" });
    }

    public async Task Send(MimeMessage message, CancellationToken ct)
    {
        using var stream = new MemoryStream();
        await message.WriteToAsync(stream, ct);
        var mail = new Message { Raw = WebEncoders.Base64UrlEncode(stream.ToArray()) };
        await gmail.Users.Messages.Send(mail, "me").ExecuteAsync(ct);
    }

    public void Dispose() => gmail.Dispose();
}
