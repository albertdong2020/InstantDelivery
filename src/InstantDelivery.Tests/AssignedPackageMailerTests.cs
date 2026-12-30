using System.Threading.Tasks;
using InstantDelivery.Api.Email;
using InstantDelivery.Domain.Entities;
using Xunit;

namespace InstantDelivery.Tests
{
    public sealed class AssignedPackageMailerTests
    {
        private const string Subject = "Instant Delivery - Nowe zlecenie";

        private static Employee NewEmployee(string email) => new Employee
        {
            FirstName = "Jan",
            LastName = "Kowalski",
            Email = email,
        };

        [Fact]
        public async Task With_email_exactly_one_mail_goes_to_it_with_the_assignment_subject()
        {
            var sender = new FakeEmailSender();
            var mailer = new AssignedPackageMailer(sender);

            await mailer.SendAssignedAsync(NewEmployee("jan@example.test"));

            var mail = Assert.Single(sender.Sent);
            Assert.Equal("jan@example.test", mail.To);
            Assert.Equal(Subject, mail.Subject);
        }

        [Fact]
        public async Task With_email_the_body_has_the_employee_name()
        {
            var sender = new FakeEmailSender();
            var mailer = new AssignedPackageMailer(sender);

            await mailer.SendAssignedAsync(NewEmployee("jan@example.test"));

            var mail = Assert.Single(sender.Sent);
            Assert.Contains("Jan Kowalski", mail.Body);
        }

        [Fact]
        public async Task Without_email_nothing_is_sent()
        {
            var sender = new FakeEmailSender();
            var mailer = new AssignedPackageMailer(sender);

            await mailer.SendAssignedAsync(NewEmployee(null));
            await mailer.SendAssignedAsync(NewEmployee(""));

            Assert.Empty(sender.Sent);
        }
    }
}
