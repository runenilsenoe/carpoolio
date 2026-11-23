using Carpoolio.Api.Repositories;
using Carpoolio.Api.Security;

namespace Carpoolio.Api.Endpoints;

public static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin").WithTags("Admin");
        group.MapGet("/access", async (HttpContext context, CarpoolRepository repository, AdminAccess access) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var user = await SessionCookie.CurrentUser(context, repository);
            return Results.Ok(new { isAdmin = access.Allows(user) });
        });
        group.MapGet("/overview", async (HttpContext context, CarpoolRepository repository, AdminAccess access,
            AdminRepository admin, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var user = await SessionCookie.CurrentUser(context, repository);
            if (user is null) return Results.Unauthorized();
            if (!access.Allows(user)) return Results.StatusCode(StatusCodes.Status403Forbidden);
            return Results.Ok(await admin.GetOverview(cancellationToken));
        }).RequireRateLimiting("dashboard");
        return api;
    }
}
