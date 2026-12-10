using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using PoApproval.Api.Data;

namespace PoApproval.Api.Users;

// Runs before every controller action. Returns 401 ProblemDetails when X-User-Id is
// missing, not a number, or not a known user; otherwise sets CurrentUser.
// Demo only, not real authentication.
public sealed class RequireUserFilter(
    AppDbContext db,
    CurrentUser currentUser,
    ProblemDetailsFactory problemDetailsFactory) : IAsyncActionFilter
{
    public const string HeaderName = "X-User-Id";

    // Lower than ModelStateInvalidFilter (-2000), so the 401 check beats model validation (400).
    public const int Order = -3000;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var header = context.HttpContext.Request.Headers[HeaderName];

        if (header.Count != 1 || !int.TryParse(header[0], out var userId))
        {
            context.Result = Unauthorized(context.HttpContext, $"The {HeaderName} header is missing or not a number.");
            return;
        }

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            context.Result = Unauthorized(context.HttpContext, $"User {userId} does not exist.");
            return;
        }

        currentUser.Set(user);
        await next();
    }

    private ObjectResult Unauthorized(HttpContext httpContext, string detail)
    {
        var problem = problemDetailsFactory.CreateProblemDetails(
            httpContext, StatusCodes.Status401Unauthorized, title: "Unknown user", detail: detail);

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status401Unauthorized,
            ContentTypes = { "application/problem+json" }
        };
    }
}
