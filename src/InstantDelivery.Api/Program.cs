using System;
using System.IO;
using InstantDelivery.Api.Accounts;
using InstantDelivery.Api.Email;
using InstantDelivery.Api.Http;
using InstantDelivery.Api.Pricing;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// 连接串必须配置，没有就启动失败，不给默认值。启动时不迁移、不灌种子数据。
var connection = builder.Configuration["ConnectionStrings:DbConnection"];
if (string.IsNullOrWhiteSpace(connection))
{
    throw new InvalidOperationException("缺少配置 ConnectionStrings:DbConnection");
}

builder.Services.AddDbContext<InstantDeliveryContext>(o => o.UseSqlServer(connection));

// JSON：Newtonsoft，属性名 camelCase，null 照样输出（Newtonsoft 默认）。
builder.Services.AddControllers().AddNewtonsoftJson(o =>
{
    o.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
});

// 模型校验由 action 自己查 ModelState，不要框架自动应答。
builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.SuppressModelStateInvalidFilter = true;
    o.SuppressMapClientErrors = true;
});

// Identity：只用 UserManager，存储是自己写的 UserStore（老表）。
builder.Services.AddIdentityCore<User>(o =>
{
    o.Password.RequiredLength = 6;
    o.Password.RequireDigit = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789@_.";
    o.User.RequireUniqueEmail = false;
});
builder.Services.Configure<PasswordHasherOptions>(o =>
{
    o.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2;
});
builder.Services.AddScoped<UserStore>();
builder.Services.AddScoped<IUserStore<User>>(sp => sp.GetRequiredService<UserStore>());

// 登录 Cookie：HttpOnly、Secure、SameSite=Strict，不设 Domain，不记住我，有效 1 天，不滑动。
builder.Services.AddAuthorization();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.ExpireTimeSpan = TimeSpan.FromDays(1);
        o.SlidingExpiration = false;
        o.Events.OnValidatePrincipal = DeactivatedAccount.ValidatePrincipalAsync;
        // 没登录、没权限都是 401，正文和老的 Web API 一样
        o.Events.OnRedirectToLogin = ctx => ApiResults.WriteUnauthorizedAsync(ctx.HttpContext);
        o.Events.OnRedirectToAccessDenied = ctx => ApiResults.WriteUnauthorizedAsync(ctx.HttpContext);
    });

var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

builder.Services.AddSingleton<IPricingStrategy, RegularPricingStrategy>();

// 邮件：Email:Host 有值才用 SmtpClient 真发；没有就只写一条日志（正文不进日志）。
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
if (string.IsNullOrWhiteSpace(builder.Configuration["Email:Host"]))
{
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
builder.Services.AddScoped<RegistrationMailer>();
builder.Services.AddScoped<AssignedPackageMailer>();

var app = builder.Build();

// 不开 CORS，不做 HTTPS 跳转。CSRF 检查放在认证之前。
app.UseMiddleware<CrossSiteWriteGuard>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
