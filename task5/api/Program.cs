using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using Task5.Features.Auth;
using Task5.Features.Users;
using Task5.Middleware;
using Task5.Services.Email;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var config = builder.Configuration;
config["PublicOrigin"] ??= config["RENDER_EXTERNAL_URL"];
if (!Uri.TryCreate(config["PublicOrigin"], UriKind.Absolute, out var origin) ||
    !(origin.Scheme == "https" || builder.Environment.IsDevelopment() && origin.IsLoopback))
    throw new InvalidOperationException("Configure PublicOrigin for email links.");
config["AllowedHosts"] += $";{origin.IdnHost}";

services.AddDbContext<AppDb>(o => o.UseNpgsql(config.GetConnectionString("Directory")));
services.AddDataProtection().SetApplicationName("Task5").PersistKeysToDbContext<AppDb>();
services.AddScoped<IPasswordValidator<ApplicationUser>, NonEmptyPasswordValidator>();
services.AddIdentityCore<ApplicationUser>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.User.AllowedUserNameCharacters = "";
})
.AddEntityFrameworkStores<AppDb>()
.AddSignInManager()
.AddDefaultTokenProviders();
services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme, o =>
{
    o.BearerTokenExpiration = TimeSpan.FromMinutes(15);
    o.RefreshTokenExpiration = TimeSpan.FromDays(7);
});
services.AddAuthorization();
services.AddValidation();
services.AddProblemDetails();
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("mail", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});
services.AddScoped<ActivityService>();
services.AddScoped<UserCommands>();
services.AddScoped<Sessions>();
services.AddSingleton<IMailTransport>(sp =>
    builder.Environment.IsDevelopment() && config["Mail:Mode"] == "Pickup"
        ? new PickupTransport(config) : new GmailTransport(config));
services.AddHostedService<EmailBackgroundService>();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();

app.UseExceptionHandler();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (ctx.Request.Path.StartsWithSegments("/api"))
        ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<UserStatusMiddleware>();
app.UseAuthorization();

var auth = app.MapGroup("/api/auth");
Register.Map(auth);
Login.Map(auth);
RefreshToken.Map(auth);
Logout.Map(auth);
ConfirmEmail.Map(auth);
ForgotPassword.Map(auth);
ResetPassword.Map(auth);

var users = app.MapGroup("/api/users").RequireAuthorization();
GetUsers.Map(users);
BlockUsers.Map(users);
UnblockUsers.Map(users);
DeleteUsers.Map(users);
DeleteUnverifiedUsers.Map(users);

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");
app.Run();
