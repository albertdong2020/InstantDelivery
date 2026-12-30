using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InstantDelivery.Api.Email;
using Microsoft.Extensions.Logging;

namespace InstantDelivery.Tests
{
    /// <summary>假的发送器：只记下来，不连 SMTP，不真的发信。</summary>
    public sealed class FakeEmailSender : IEmailSender
    {
        public List<SentMail> Sent { get; } = new List<SentMail>();

        public Task SendAsync(string to, string subject, string htmlBody)
        {
            Sent.Add(new SentMail { To = to, Subject = subject, Body = htmlBody });
            return Task.CompletedTask;
        }
    }

    public sealed class SentMail
    {
        public string To { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
    }

    /// <summary>假的日志：把每条消息的正文记下来，用来检查日志里有没有不该有的东西。</summary>
    public sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = new List<string>();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => new NoScope();

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception,
            Func<TState, Exception, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }

        private sealed class NoScope : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
