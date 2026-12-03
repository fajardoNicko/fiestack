using Fiestack.Services;

namespace Fiestack.Infrastructure;

public static class Visitor
{
    public const string CookieName = ".Fiestack.Visitor";
    private const string ItemKey = "fiestack-visitor";

    public static string Id(HttpContext context)
    {
        if (context.Items[ItemKey] is string known) return known;
        var id = context.Request.Cookies[CookieName];
        if (!FiestaService.IsValidVisitorId(id))
        {
            id = Guid.NewGuid().ToString("N");
            context.Response.Cookies.Append(CookieName, id, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = context.Request.IsHttps,
                Expires = DateTimeOffset.UtcNow.AddYears(1),
            });
        }
        context.Items[ItemKey] = id;
        return id!;
    }
}
