using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ei_back.UserInterface.Api;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class TrustedSessionOriginAttribute() : TypeFilterAttribute(typeof(TrustedSessionOriginFilter));

internal sealed class TrustedSessionOriginFilter(ICorsPolicyProvider corsPolicyProvider) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var origins = request.Headers.Origin;
        if (origins.Count == 1 && origins[0] is { Length: > 0 } origin)
        {
            var sameOrigin = request.Host.HasValue && origin == $"{request.Scheme}://{request.Host}";
            var policy = await corsPolicyProvider.GetPolicyAsync(context.HttpContext, null);
            if (sameOrigin || policy?.IsOriginAllowed(origin) == true)
                return;
        }

        context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }
}
