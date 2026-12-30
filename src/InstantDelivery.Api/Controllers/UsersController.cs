using System;
using System.Linq;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Common.Enums;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 用户（批 5 的 Page，批 8 的 ChangeRole）。只许 Admin。
    /// </summary>
    [Authorize(Roles = "Admin")]
    [Route("Users")]
    public class UsersController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;

        public UsersController(InstantDeliveryContext context)
        {
            _context = context;
        }

        /// <summary>
        /// 只列有员工记录的用户。分页之后再查每页用户的角色，取第一个（照老代码：没有角色时报错，即 500）。
        /// </summary>
        [HttpGet("Page")]
        public IActionResult GetPage([FromQuery] PageQuery query)
        {
            var dtos = _context.Employees
                .Where(e => e.User != null)
                .Select(UserMapping.ToDto);
            var result = PagingHelper.GetPagedResult(dtos, query);

            var ids = result.PageCollection.Select(d => d.Id).ToList();
            var roles = (from u in _context.Users
                         where ids.Contains(u.Id)
                         from ur in u.Roles
                         join r in _context.Roles on ur.RoleId equals r.Id
                         select new { UserId = u.Id, r.Name }).ToList();
            foreach (var dto in result.PageCollection)
            {
                var name = roles.Where(r => r.UserId == dto.Id).Select(r => r.Name).First();
                dto.Role = (Role)Enum.Parse(typeof(Role), name);
            }
            return Ok(result);
        }

        /// <summary>
        /// 改角色：正文是 Role 的数字（或名字）。先去掉全部角色，再加上新的，一次 SaveChanges。
        /// 老代码没有检查 ModelState，这里也不查：正文为空时老代码拿到 Role 的默认值 Admin，这里一样。
        /// 已经登录的 Cookie 里还是旧角色（角色写在登录时的 Claim 里），要重新登录才生效，照老的。
        /// 找不到角色名（例如数字超出范围）时老代码抛异常，这里也抛（500），什么都不改。
        /// </summary>
        [HttpPost("ChangeRole/{username}")]
        public IActionResult ChangeRole(string username, [FromBody] Role newRole)
        {
            var user = _context.Users.FirstOrDefault(u => u.UserName == username);
            if (user == null)
            {
                return NotFound();
            }
            var role = _context.Roles.Single(r => r.Name == newRole.ToString());

            var userRoles = _context.Set<AccountUserRole>();
            var current = userRoles.Where(ur => ur.UserId == user.Id).ToList();
            userRoles.RemoveRange(current.Where(ur => ur.RoleId != role.Id));
            if (!current.Any(ur => ur.RoleId == role.Id))
            {
                userRoles.Add(new AccountUserRole { UserId = user.Id, RoleId = role.Id });
            }
            _context.SaveChanges();
            return Ok();
        }
    }
}
