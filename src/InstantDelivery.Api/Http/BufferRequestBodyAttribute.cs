using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InstantDelivery.Api.Http
{
    /// <summary>
    /// 让动作能在模型绑定之后把请求体再读一遍。
    /// 原因：带路由参数的动作，MVC 绑定参数时会先把表单读完（表单 "=5" 就被吃掉了），
    /// 动作里再读 Request.Body 就是空的。资源过滤器在绑定之前执行，这里把请求体换成可以倒回去的流。
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public sealed class BufferRequestBodyAttribute : Attribute, IResourceFilter
    {
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            context.HttpContext.Request.EnableBuffering();
        }

        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
