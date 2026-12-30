using System;
using System.Threading.Tasks;
using InstantDelivery.Api.Email;
using InstantDelivery.Domain.Entities;
using Xunit;

namespace InstantDelivery.Tests
{
    public sealed class RegistrationMailerTests
    {
        private const string Subject = "Instant Delivery - Rejestracja";
        private const string UserName = "jankowalski";

        // 密码在运行时生成，代码里没有密码字面量
        private static string NewPassword() => Guid.NewGuid().ToString("N").Substring(0, 15);

        private static Employee NewEmployee(string email) => new Employee
        {
            FirstName = "Jan",
            LastName = "Kowalski",
            Email = email,
        };

        [Fact]
        public async Task With_email_exactly_one_mail_goes_to_it_with_the_registration_subject()
        {
            var sender = new FakeEmailSender();
            var mailer = new RegistrationMailer(sender);

            await mailer.SendRegistrationAsync(NewEmployee("jan@example.test"), UserName, NewPassword());

            var mail = Assert.Single(sender.Sent);
            Assert.Equal("jan@example.test", mail.To);
            Assert.Equal(Subject, mail.Subject);
        }

        [Fact]
        public async Task With_email_the_body_has_the_login_name()
        {
            var sender = new FakeEmailSender();
            var mailer = new RegistrationMailer(sender);

            await mailer.SendRegistrationAsync(NewEmployee("jan@example.test"), UserName, NewPassword());

            var mail = Assert.Single(sender.Sent);
            Assert.Contains(UserName, mail.Body);
        }

        [Fact]
        public async Task Without_email_nothing_is_sent()
        {
            var sender = new FakeEmailSender();
            var mailer = new RegistrationMailer(sender);

            await mailer.SendRegistrationAsync(NewEmployee(null), UserName, NewPassword());
            await mailer.SendRegistrationAsync(NewEmployee(""), UserName, NewPassword());

            Assert.Empty(sender.Sent);
        }

        [Fact]
        public async Task Without_configuration_the_log_does_not_contain_the_password()
        {
            var logger = new ListLogger<LoggingEmailSender>();
            var mailer = new RegistrationMailer(new LoggingEmailSender(logger));
            var password = NewPassword();

            await mailer.SendRegistrationAsync(NewEmployee("jan@example.test"), UserName, password);

            Assert.NotEmpty(logger.Messages);
            foreach (var line in logger.Messages)
            {
                Assert.DoesNotContain(password, line);
            }
        }
    }
}
