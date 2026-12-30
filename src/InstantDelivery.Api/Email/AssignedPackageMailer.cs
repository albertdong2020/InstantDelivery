using System.Threading.Tasks;
using InstantDelivery.Domain.Entities;

namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 分配包裹后通知员工的邮件（批 7，照老的 EMailHelper.AssignedPackageBody）。
    /// 收件地址为空就不发（老的 SendEmail 同样直接返回）。
    /// 老代码的发件人（写死的地址）不搬，发件人来自 Email:* 配置。
    /// </summary>
    public sealed class AssignedPackageMailer
    {
        public const string Subject = "Instant Delivery - Nowe zlecenie";

        private readonly IEmailSender _sender;

        public AssignedPackageMailer(IEmailSender sender)
        {
            _sender = sender;
        }

        public Task SendAssignedAsync(Employee employee)
        {
            if (string.IsNullOrEmpty(employee.Email))
            {
                return Task.CompletedTask;
            }
            return _sender.SendAsync(employee.Email, Subject, AssignedBody(employee));
        }

        /// <summary>
        /// 正文照老代码，包括老代码里多出来的 &lt;/strong&gt; 标签（照录）。
        /// </summary>
        public static string AssignedBody(Employee employee)
        {
            return @"Witaj " + employee.FirstName + " " + employee.LastName + " , " +
                   "<br />Otrzymałeś nowe zlecenie. Sprawdź stan w systemie." +
                   "</strong><em><br /><br />Pozdrawiamy, <br />Zespół Instant Delivery</em>";
        }
    }
}
