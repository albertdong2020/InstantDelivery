using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 真的发信：SmtpClient，服务器、账号、密码、发件人都来自 Email:*。
    /// 发送失败时异常直接抛出（调用方返回 500，和老代码一样）。
    /// </summary>
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly EmailOptions _options;

        public SmtpEmailSender(IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(string to, string subject, string htmlBody)
        {
            var from = string.IsNullOrWhiteSpace(_options.From) ? _options.Username : _options.From;
            using var message = new MailMessage
            {
                From = new MailAddress(from, "Instant Delivery"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true,
            };
            message.To.Add(to);
            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.Username, _options.Password),
            };
            await client.SendMailAsync(message);
        }
    }
}
