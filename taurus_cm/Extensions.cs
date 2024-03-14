using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace taurus_cm
{
    public static class Extensions
    {
        public static IHtmlContent Safe(this IHtmlHelper _, string? value)
        {
            var encoder = HtmlEncoder.Create(UnicodeRanges.All);
            return new HtmlString(encoder.Encode(value ?? ""));
        }

        public static Guid GetAuthUserId(this ClaimsPrincipal claims)
        {
            return new Guid(claims.FindFirst(ClaimTypes.NameIdentifier).Value);
        }
    }
}
