namespace InstantDelivery.Api.Email
{
    /// <summary>
    /// 配置 Email:*（服务器、账号、密码、发件人都从配置读，代码里没有默认值）。
    /// Email:Host 为空时不发信，改用只写日志的实现。
    /// </summary>
    public sealed class EmailOptions
    {
        /// <summary>SMTP 服务器。</summary>
        public string Host { get; set; }

        /// <summary>SMTP 端口，默认 587。</summary>
        public int Port { get; set; } = 587;

        /// <summary>是否用 SSL，默认开（老代码也是开的）。</summary>
        public bool EnableSsl { get; set; } = true;

        /// <summary>SMTP 登录账号。</summary>
        public string Username { get; set; }

        /// <summary>SMTP 登录密码。</summary>
        public string Password { get; set; }

        /// <summary>发件人地址；为空时用登录账号。</summary>
        public string From { get; set; }
    }
}
