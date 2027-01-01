using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InstantDelivery.Api.Accounts
{
    /// <summary>
    /// 停用账号：用老表已有的 LockoutEnabled、LockoutEndDateUtc，不加列。
    /// 停用的意思是 LockoutEndDateUtc 晚于现在（UTC）。
    /// </summary>
    public static class DeactivatedAccount
    {
        /// <summary>
        /// 停用时写入的结束时间。不用 DateTime.MaxValue：这一列是 datetime，会溢出。
        /// </summary>
        public static readonly DateTime DeactivatedUntil = new DateTime(9999, 12, 31);

        public static void Deactivate(User user)
        {
            user.LockoutEnabled = true;
            user.LockoutEndDateUtc = DeactivatedUntil;
        }

        public static bool IsDeactivated(DateTime? lockoutEndDateUtc) =>
            lockoutEndDateUtc.HasValue && lockoutEndDateUtc.Value > DateTime.UtcNow;

        /// <summary>
        /// Cookie 校验：账号已停用或已不存在，就拒绝这个 Cookie（结果是 401）。
        /// 角色不在这里刷新，仍以 Cookie 里的为准（改角色后要重新登录）。
        /// </summary>
        public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                context.RejectPrincipal();
                return;
            }
            var db = context.HttpContext.RequestServices.GetRequiredService<InstantDeliveryContext>();
            var account = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.LockoutEndDateUtc })
                .FirstOrDefaultAsync();
            if (account == null || IsDeactivated(account.LockoutEndDateUtc))
            {
                context.RejectPrincipal();
            }
        }
    }
}
