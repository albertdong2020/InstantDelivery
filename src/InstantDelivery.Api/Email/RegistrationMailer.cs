using System.Threading.Tasks;
using InstantDelivery.Domain.Entities;

namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 新员工的注册邮件。收件地址为空就不发（老代码同样）。正文照老的 RegistrationBody。
    /// </summary>
    public sealed class RegistrationMailer
    {
        public const string Subject = "Instant Delivery - Rejestracja";

        private readonly IEmailSender _sender;

        public RegistrationMailer(IEmailSender sender)
        {
            _sender = sender;
        }

        public Task SendRegistrationAsync(Employee employee, string userName, string password)
        {
            if (string.IsNullOrEmpty(employee.Email))
            {
                return Task.CompletedTask;
            }
            return _sender.SendAsync(employee.Email, Subject, RegistrationBody(employee, userName, password));
        }

        public static string RegistrationBody(Employee employee, string userName, string password)
        {
            return @"Witaj " + employee.FirstName + " " + employee.LastName + " , " +
                   "<br /><br />Twoje konto zostało zarejestrowane.<br />Nazwa użytkownika: <strong>"
                   + userName + "</strong><br />" +
                   "Hasło: <strong>" + password +
                   "</strong><em><br /><br />Pozdrawiamy, <br />Zespół Instant Delivery</em>";
        }
    }
}
