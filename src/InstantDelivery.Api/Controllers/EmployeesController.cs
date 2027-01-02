using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using InstantDelivery.Api.Accounts;
using InstantDelivery.Api.Email;
using InstantDelivery.Api.Http;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Common.Enums;
using InstantDelivery.Common.Extensions;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Domain.Extensions;
using InstantDelivery.Model.Employees;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 员工：读（5 个只读端点）和写（新增、改、删、换车）。
    /// </summary>
    [Authorize]
    [Route("Employees")]
    public class EmployeesController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly RegistrationMailer _mailer;

        public EmployeesController(InstantDeliveryContext context, IPasswordHasher<User> passwordHasher,
            RegistrationMailer mailer)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _mailer = mailer;
        }

        [Authorize(Roles = nameof(Role.Courier))]
        [HttpGet("LoggedCourierData")]
        public IActionResult GetLoggedCourierData()
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = _context.Employees.FirstOrDefault(e => e.User.Id == id);
            // 找不到（例如客户）返回空的 EmployeeDto，不是 404
            var result = employee == null ? new EmployeeDto() : EmployeeMapping.Map(employee);
            return Ok(result);
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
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
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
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

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Packages/Page")]
        public IActionResult PackagesPage([FromQuery] PageQuery query, string firstName = "",
            string lastName = "", string email = "")
        {
            var employees = ApplyFilters(GetAllCouriers(), firstName, lastName, email);
            var dtos = employees.Select(EmployeeMapping.ToPackagesDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Vehicles/Page")]
        public IActionResult VehiclesPage([FromQuery] PageQuery query, string firstName = "",
            string lastName = "", string email = "")
        {
            var employees = ApplyFilters(GetAllCouriers(), firstName, lastName, email);
            var dtos = employees.Select(EmployeeMapping.ToVehiclesDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        /// <summary>
        /// 添加员工。账号和员工在同一次 SaveChanges 里写入（EF 在一个事务里提交），要么都有，要么都没有。
        /// 登录名、密码的规则照老的：名+姓小写、去掉国家字符，重名加数字；密码 15 位随机。
        /// 邮件在保存之后发（和老代码一样：发送失败时员工已经保存，返回 500）。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] EmployeeAddDto newEmployee)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            var employee = new Employee();
            CopyFields(newEmployee, employee);
            employee.MotherName = newEmployee.MotherName;
            employee.FatherName = newEmployee.FatherName;

            var userName = GenerateUserName(employee);
            if (_context.Users.Any(u => u.UserName == userName))
            {
                return ApiResults.Empty(400);
            }
            var password = RandomString(15);
            // 角色找不到（包括没有传角色）时抛异常 → 500，和老代码一样；但这时什么都没写。
            var roleName = newEmployee.Role?.ToString() ?? string.Empty;
            var role = _context.Roles.Single(r => r.Name == roleName);

            var user = new InstantDelivery.Domain.Entities.User
            {
                UserName = userName,
                SecurityStamp = Guid.NewGuid().ToString(),
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.Roles.Add(new AccountUserRole { RoleId = role.Id });
            employee.User = user;
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();

            await _mailer.SendRegistrationAsync(employee, userName, password);
            return Ok(employee.Id);
        }

        /// <summary>
        /// 改员工。和新增用同一套 EmployeeDto 的规则：先查资料（不合格 400、空正文），再查员工在不在（404）。不改角色。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPut]
        public IActionResult Put([FromBody] EmployeeDto employee)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            var oldEmployee = _context.Employees.Find(employee.Id);
            if (oldEmployee == null)
            {
                return NotFound();
            }
            CopyFields(employee, oldEmployee);
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 删员工。手上“配送中”的包裹改回“在仓库”（要先 Include 包裹，没有 lazy loading）。
        /// 账号不删，而是停用（LockoutEndDateUtc 设为 9999-12-31，和删除在同一次 SaveChanges 里）；
        /// 没有账号的员工照样能删。角色和包裹历史保留。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var employee = _context.Employees
                .Include(e => e.Packages)
                .Include(e => e.User)
                .SingleOrDefault(e => e.Id == id);
            if (employee == null)
            {
                return NotFound();
            }
            foreach (var package in employee.Packages.Where(p => p.Status == PackageStatus.InDelivery))
            {
                package.Status = PackageStatus.InWarehouse;
            }
            if (employee.User != null)
            {
                DeactivatedAccount.Deactivate(employee.User);
            }
            _context.Employees.Remove(employee);
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 换车（要先 Include 原来的车）。没传车（空）表示收回。传了车编号但车不存在：404、空正文，原来的车不变。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("ChangeVehicle")]
        public IActionResult ChangeVehicle(int employeeId, int? vehicleId = null)
        {
            var owner = _context.Employees
                .Include(e => e.Vehicle)
                .FirstOrDefault(e => e.Id == employeeId);
            if (owner == null)
            {
                return NotFound();
            }
            if (vehicleId.HasValue)
            {
                var vehicle = _context.Vehicles.Find(vehicleId.Value);
                if (vehicle == null)
                {
                    return NotFound();
                }
                owner.Vehicle = vehicle;
            }
            else
            {
                owner.Vehicle = null;
            }
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>照老的 AutoMapper（Employee ⇄ EmployeeDto）复制字段；角色不复制（Employee 上没有）。</summary>
        private static void CopyFields(EmployeeDto source, Employee target)
        {
            // 不复制 Id：新增时由数据库生成（EF Core 会把它插进自增列而报错），修改时本来就相同
            target.FirstName = source.FirstName;
            target.Gender = source.Gender;
            target.LastName = source.LastName;
            target.DateOfBirth = source.DateOfBirth;
            target.PhoneNumber = source.PhoneNumber;
            target.Email = source.Email;
            target.Pesel = source.Pesel;
            target.Comments = source.Comments;
            target.Salary = source.Salary;
            target.HireDate = source.HireDate;
        }

        private static string RandomString(int length)
        {
            const string valid = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890!@";
            var chars = new char[length];
            for (var i = 0; i < length; i++)
            {
                chars[i] = valid[RandomNumberGenerator.GetInt32(valid.Length)];
            }
            return new string(chars);
        }

        /// <summary>照老的 GenerateUserName：名+姓小写、去掉国家字符；已有同名则加数字 1, 2, …</summary>
        private string GenerateUserName(Employee employee)
        {
            var username = (employee.FirstName + employee.LastName).ToLower().ReplaceNationalCharacters();
            if (_context.Users.Any(u => u.UserName == username))
            {
                var i = 1;
                while (_context.Users.Any(u => u.UserName == username + i))
                {
                    i++;
                }
                username = username + i;
            }
            return username;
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
