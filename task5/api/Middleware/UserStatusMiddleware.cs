using Microsoft.AspNetCore.Authorization;

namespace Task5.Middleware;

public sealed class UserStatusMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDb db)
    {
        if (context.User.Identity?.IsAuthenticated == true && context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() != null)
        {
            var id = Sessions.UserId(context.User);
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, context.RequestAborted);
            if (Sessions.Denied(user, context.User) is { } error)
            {
                context.Response.StatusCode = error == "expired" ? 401 : 403;
                await context.Response.WriteAsJsonAsync(new { error });
                return;
            }
        }
        await next(context);
    }
}
