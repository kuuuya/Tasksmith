using System.Security.Claims;
using FableTodo.Application.Common;

namespace FableTodo.Api.Endpoints;

public static class EndpointHelpers
{
    /// <summary>JWT の sub クレームから現在ユーザーの ID を取り出す。</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub")
            ?? throw new InvalidOperationException("Authenticated principal has no user id claim.");

        return Guid.Parse(sub);
    }

    /// <summary>Result の失敗を HTTP レスポンスへ変換する。</summary>
    public static IResult ToProblem(this Error error) => error.Code switch
    {
        Error.ConflictCode => Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: error.Message),
        Error.ForbiddenCode => Results.Problem(statusCode: StatusCodes.Status403Forbidden, detail: error.Message),
        Error.UnauthorizedCode => Results.Problem(statusCode: StatusCodes.Status401Unauthorized, detail: error.Message),
        _ => Results.NotFound(),
    };
}
