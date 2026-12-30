using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace InstantDelivery.Api.Http
{
    /// <summary>
    /// 跨站写入拦截（代替 CSRF 令牌）。放在认证之前。
    /// 非 GET/HEAD/OPTIONS 的请求：
    ///   有 Sec-Fetch-Site：只放行 same-origin 和 none；
    ///   没有它但有 Origin：Origin 必须等于本请求的 scheme://host；
    ///   两个都没有：放行（不是浏览器）。
    /// 不放行的返回 400，正文为空。
    /// </summary>
    public sealed class CrossSiteWriteGuard
    {
        private readonly RequestDelegate _next;

        public CrossSiteWriteGuard(RequestDelegate next)
        {
            _next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            var method = context.Request.Method;
            var safe = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
            if (!safe && !Allowed(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            }
            return _next(context);
        }

        private static bool Allowed(HttpRequest request)
        {
            if (request.Headers.TryGetValue("Sec-Fetch-Site", out var site) && !StringValues.IsNullOrEmpty(site))
            {
                return site == "same-origin" || site == "none";
            }
            if (request.Headers.TryGetValue("Origin", out var origin) && !StringValues.IsNullOrEmpty(origin))
            {
                return string.Equals(origin.ToString(), request.Scheme + "://" + request.Host.ToString(),
                    StringComparison.OrdinalIgnoreCase);
            }
            return true;
        }
    }
}
