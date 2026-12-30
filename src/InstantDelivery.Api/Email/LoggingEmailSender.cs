using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 没有配置邮件服务器时用：只写一条日志，不发信。
    /// 只记收件人和标题，不记正文（正文里有新员工的密码）。
    /// </summary>
    public sealed class LoggingEmailSender : IEmailSender
    {
        private readonly ILogger<LoggingEmailSender> _logger;

        public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(string to, string subject, string htmlBody)
        {
            _logger.LogWarning("未配置 Email:Host，邮件没有发出。收件人：{To}，标题：{Subject}", to, subject);
            return Task.CompletedTask;
        }
    }
}
