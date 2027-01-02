using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using InstantDelivery.Api.Accounts;
using InstantDelivery.Api.Http;
using InstantDelivery.Common.Enums;
using InstantDelivery.Model;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using AppUser = InstantDelivery.Domain.Entities.User;

namespace InstantDelivery.Api.Controllers
{
    [Authorize]
    [Route("Account")]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly UserStore _store;

        public AccountController(UserManager<AppUser> userManager, UserStore store)
        {
            _userManager = userManager;
            _store = store;
        }

        /// <summary>登录：成功设置 Cookie；失败的正文和老的 /Token 一样。</summary>
        [AllowAnonymous]
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromForm] string username, [FromForm] string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                return InvalidGrant();
            }

            var user = await _userManager.FindByNameAsync(username);
            // 只校验密码，不走 CheckPasswordAsync，保证登录时不会把哈希写回去。
            if (user == null || DeactivatedAccount.IsDeactivated(user.LockoutEndDateUtc)
                || string.IsNullOrEmpty(user.PasswordHash) ||
                _userManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
                == PasswordVerificationResult.Failed)
            {
                return InvalidGrant();
            }

            var roles = await _store.GetRoleNamesAsync(user.Id);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName),
            };
            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false });

            return Ok(new { userName = user.UserName });
        }

        /// <summary>退出：清掉 Cookie。</summary>
        [AllowAnonymous]
        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok();
        }

        /// <summary>返回角色（角色取自登录时写进 Cookie 的 Claim，改了角色要重新登录）。</summary>
        [HttpGet("Roles")]
        public IActionResult GetRoles()
        {
            Role[] roles = User.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => Enum.Parse<Role>(c.Value))
                .ToArray();
            return Ok(roles);
        }

        /// <summary>Identity 在当前密码不对时返回的错误代码（PasswordMismatch）。</summary>
        private const string WrongCurrentPasswordCode = "PasswordMismatch";

        /// <summary>改密码。</summary>
        [HttpPost("ChangePassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.ModelState(ModelState, nameof(dto));
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
                if (result.Succeeded)
                {
                    return Ok();
                }
                // 当前密码不对：400、空正文（批 16c 修好，原来是 500）。
                if (result.Errors.Any(e => e.Code == WrongCurrentPasswordCode))
                {
                    return ApiResults.Empty(400);
                }
            }

            return StatusCode(500);
        }

        private static IActionResult InvalidGrant() => ApiResults.Json(400, new
        {
            error = "invalid_grant",
            error_description = "The user name or password is incorrect.",
        });
    }
}
