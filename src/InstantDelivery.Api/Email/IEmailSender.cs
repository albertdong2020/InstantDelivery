using System.Threading.Tasks;

namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 发邮件的接口。真的实现是 SmtpEmailSender（SmtpClient）；没有配置 Email:Host 时用 LoggingEmailSender。
    /// 实现不许把正文写进日志：正文里有新员工的密码。
    /// </summary>
    public interface IEmailSender
    {
        Task SendAsync(string to, string subject, string htmlBody);
    }
}
