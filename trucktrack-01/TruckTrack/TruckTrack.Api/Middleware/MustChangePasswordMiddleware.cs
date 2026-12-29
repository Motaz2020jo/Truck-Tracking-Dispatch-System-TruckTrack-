using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TruckTrack.Api.Middleware;

public class MustChangePasswordMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var isAnonymousEndpoint = context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

        if (!isAnonymousEndpoint && context.User.Identity?.IsAuthenticated == true)
        {
            var mustChange = context.User.FindFirstValue("must_change_password");
            if (string.Equals(mustChange, "true", StringComparison.OrdinalIgnoreCase))
            {
                var path = context.Request.Path.Value ?? string.Empty;
                var isAllowedPath =
                    path.StartsWith("/api/auth/change-password", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/api/auth/login", StringComparison.OrdinalIgnoreCase);

                if (!isAllowedPath)
                {
                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Detail = "You must change your temporary password before accessing the system."
                    };

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(problem);
                    return;
                }
            }
        }

        await next(context);
    }
}