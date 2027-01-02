using System.Text.RegularExpressions;
static class Guests
{
    public static void MapGuests(this WebApplication app)
    {
        app.MapGet("/api/me", GetProfile);
        app.MapPost("/api/me", SaveProfile);
    }

    static async Task<IResult> GetProfile(Database db, HttpContext http)
    {
        var guest = await db.Current(http);

        return Results.Json(new { guest = guest?.ToProfile() });
    }
    static async Task<IResult> SaveProfile(Database db, HttpContext http, SetProfile input)
    {
        var name = input.Name?.Trim();

        if (string.IsNullOrEmpty(name) || name.Length > 32 || !Regex.IsMatch(input.Color ?? "", "^#[0-9a-fA-F]{6}$"))
            return Results.BadRequest("Choose a nickname and a color.");

        var guest = await db.Current(http);
        if (guest == null)
        {
            var token = Database.Token();
            guest = new Guest { Name = name, Session = Database.Hash(token), Color = input.Color! };
            db.Guests.Add(guest);

            http.Response.Cookies.Append("task7", token, new CookieOptions
            {
                HttpOnly = true, Secure = http.Request.IsHttps,
                SameSite = SameSiteMode.Lax, Path = "/",
                MaxAge = TimeSpan.FromDays(365)
            });
        }

        guest.Name = name;
        guest.Color = input.Color!;
        await db.SaveChangesAsync();

        return Results.Ok(guest.ToProfile());
    }
}
