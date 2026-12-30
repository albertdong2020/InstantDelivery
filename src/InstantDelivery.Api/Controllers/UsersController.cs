using System;
using System.Linq;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Common.Enums;
using InstantDelivery.Domain;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 用户（批 5）：只有 Page。只许 Admin；ChangeRole 在批 8。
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
    }
}
