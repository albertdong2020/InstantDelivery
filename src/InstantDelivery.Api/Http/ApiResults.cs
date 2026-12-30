using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json;

namespace InstantDelivery.Api.Http
{
    /// <summary>
    /// 出错时的应答，和老的 Web API 正文一样（不用 ProblemDetails）。以后各批共用。
    /// 老的写法 → 这里的写法：
    ///   BadRequest()              → Empty(400)
    ///   NotFound()                → Empty(404)
    ///   BadRequest("文字")         → Message(400, "文字")       {"message": "文字"}
    ///   BadRequest(ModelState)    → ModelState(state, "参数名")  {"message": "The request is invalid.", "modelState": {"参数名.属性": [...]}}
    /// </summary>
    public static class ApiResults
    {
        public const string Refused = "Authorization has been denied for this request.";
        public const string InvalidRequest = "The request is invalid.";

        public static IActionResult Empty(int status) => new StatusCodeResult(status);

        public static IActionResult Message(int status, string text) => Json(status, new { message = text });

        public static IActionResult Json(int status, object value) => new ObjectResult(value) { StatusCode = status };

        /// <summary>
        /// ASP.NET Core 的 ModelState 键不带 action 参数名（[FromBody] 的属性键就是属性名），这里补上前缀。
        /// </summary>
        public static IActionResult ModelState(ModelStateDictionary state, string parameter)
        {
            var errors = new Dictionary<string, string[]>();
            foreach (var entry in state)
            {
                if (entry.Value.Errors.Count == 0)
                {
                    continue;
                }
                var key = string.IsNullOrEmpty(entry.Key) ? parameter : parameter + "." + entry.Key;
                errors[key] = entry.Value.Errors.Select(e => e.ErrorMessage).ToArray();
            }
            return Json(400, new { message = InvalidRequest, modelState = errors });
        }

        /// <summary>
        /// Cookie 认证的“没登录”和“没权限”事件共用：401 + 老的正文。
        /// </summary>
        public static Task WriteUnauthorizedAsync(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            return context.Response.WriteAsync(JsonConvert.SerializeObject(new { message = Refused }));
        }
    }
}
