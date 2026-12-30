using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Security.Claims;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Common.Enums;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Domain.Extensions;
using InstantDelivery.Model.Employees;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 员工：只迁了 5 个只读端点。写操作在批 6。
    /// </summary>
    [Authorize]
    [Route("Employees")]
    public class EmployeesController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;

        public EmployeesController(InstantDeliveryContext context)
        {
            _context = context;
        }

        [HttpGet("LoggedCourierData")]
        public IActionResult GetLoggedCourierData()
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = _context.Employees.FirstOrDefault(e => e.User.Id == id);
            // 找不到（例如客户）返回空的 EmployeeDto，不是 404
            var result = employee == null ? new EmployeeDto() : EmployeeMapping.Map(employee);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            var employee = _context.Employees.Find(id);
            if (employee == null)
            {
                return NotFound();
            }
            return Ok(EmployeeMapping.Map(employee));
        }

        /// <summary>
        /// 照老的写法：先按员工分页（没有账号的员工也算在页里），再按账号角色展开，
        /// 所以没有账号（或没有角色）的员工要在分页之后才被去掉，一页可能不满。
        /// </summary>
        [HttpGet("Page")]
        public IActionResult GetPage([FromQuery] PageQuery query, string firstName = "",
            string lastName = "", string email = "")
        {
            var employees = ApplyFilters(_context.Employees, firstName, lastName, email);
            if (string.IsNullOrEmpty(query.SortProperty))
            {
                employees = employees.OrderBy(e => e.Id);
            }
            else if (query.SortDirection == ListSortDirection.Descending)
            {
                employees = employees.OrderByDescendingProperty(query.SortProperty);
            }
            else
            {
                employees = employees.OrderByProperty(query.SortProperty);
            }
            var pageCount = (int)Math.Ceiling(employees.Count() / (double)query.PageSize);
            var page = employees
                .Skip((query.PageIndex - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(EmployeeMapping.ToDto)
                .ToList();

            // 每个员工的角色名（按账号的角色，和老的 inner join 一样：没有角色就没有行）
            var ids = page.Select(d => d.Id).ToList();
            var roles = (from e in _context.Employees
                         where ids.Contains(e.Id)
                         from ur in e.User.Roles
                         join r in _context.Roles on ur.RoleId equals r.Id
                         select new { EmployeeId = e.Id, r.Name }).ToList();

            var dtos = new List<EmployeeDto>();
            foreach (var dto in page)
            {
                foreach (var role in roles.Where(r => r.EmployeeId == dto.Id))
                {
                    var row = Copy(dto);
                    row.Role = (Role)Enum.Parse(typeof(Role), role.Name);
                    dtos.Add(row);
                }
            }
            return Ok(new PagedResult<EmployeeDto>
            {
                PageCount = pageCount,
                PageCollection = dtos,
            });
        }

        [HttpGet("Packages/Page")]
        public IActionResult PackagesPage([FromQuery] PageQuery query, string firstName = "",
            string lastName = "", string email = "")
        {
            var employees = ApplyFilters(GetAllCouriers(), firstName, lastName, email);
            var dtos = employees.Select(EmployeeMapping.ToPackagesDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [HttpGet("Vehicles/Page")]
        public IActionResult VehiclesPage([FromQuery] PageQuery query, string firstName = "",
            string lastName = "", string email = "")
        {
            var employees = ApplyFilters(GetAllCouriers(), firstName, lastName, email);
            var dtos = employees.Select(EmployeeMapping.ToVehiclesDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        private static IQueryable<Employee> ApplyFilters(IQueryable<Employee> source, string firstName,
            string lastName, string email)
        {
            var result = source;
            if (!string.IsNullOrEmpty(firstName))
            {
                result = result.Where(e => e.FirstName.StartsWith(firstName));
            }
            if (!string.IsNullOrEmpty(lastName))
            {
                result = result.Where(e => e.LastName.StartsWith(lastName));
            }
            if (!string.IsNullOrEmpty(email))
            {
                result = result.Where(e => e.Email.StartsWith(email));
            }
            return result;
        }

        private IQueryable<Employee> GetAllCouriers()
        {
            var courierRoleId = _context.Roles.First(r => r.Name == Role.Courier.ToString()).Id;
            return _context.Employees
                .Where(e => e.User.Roles.Any(r => r.RoleId == courierRoleId));
        }

        private static EmployeeDto Copy(EmployeeDto d) => new EmployeeDto
        {
            Id = d.Id,
            FirstName = d.FirstName,
            Gender = d.Gender,
            LastName = d.LastName,
            DateOfBirth = d.DateOfBirth,
            PhoneNumber = d.PhoneNumber,
            Email = d.Email,
            Pesel = d.Pesel,
            Comments = d.Comments,
            Salary = d.Salary,
            HireDate = d.HireDate,
            Role = d.Role,
        };
    }
}
