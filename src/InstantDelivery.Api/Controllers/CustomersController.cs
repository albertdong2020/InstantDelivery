using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using InstantDelivery.Api.Http;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Api.Pricing;
using InstantDelivery.Common.Enums;
using InstantDelivery.Common.Extensions;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Customers;
using InstantDelivery.Model.Packages;
using InstantDelivery.Model.Paging;
using InstantDelivery.Model.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using AppUser = InstantDelivery.Domain.Entities.User;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 客户端点：Register（批 8，不用登录）、SendPackage、UpdateProfile（批 8），以及只读的 Packages/Page、Packages/Statistics、Address、Profile（批 5）。
    /// 没有登录客户（找不到当前账号的客户）时返回 400 和空正文，照老代码。
    /// </summary>
    [Authorize]
    [Route("Customers")]
    public class CustomersController : ControllerBase
    {
        /// <summary>用户名有不许用的字符（批 16c 起写明原因；允许的字符和老的规则一样）。</summary>
        public const string InvalidUserNameMessage = "Nazwa użytkownika może zawierać tylko litery bez polskich znaków, cyfry oraz znaki @ _ .";

        /// <summary>用户名已被占用（老代码的波兰语提示，照录）。</summary>
        public const string UserNameTakenMessage = "Ta nazwa użytkownika jest już zajęta";

        private readonly InstantDeliveryContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IPasswordHasher<AppUser> _passwordHasher;
        private readonly IPricingStrategy _pricingStrategy;

        public CustomersController(InstantDeliveryContext context, UserManager<AppUser> userManager,
            IPasswordHasher<AppUser> passwordHasher, IPricingStrategy pricingStrategy)
        {
            _context = context;
            _userManager = userManager;
            _passwordHasher = passwordHasher;
            _pricingStrategy = pricingStrategy;
        }

        /// <summary>
        /// 注册客户（不用登录）。账号、角色、客户在同一次 SaveChanges 里写入，要么都有，要么都没有。
        /// 用户名和密码的规则由 Identity 的 validator 检查（和老的 UserManager.Create 一样）。先查用户名，再查密码；
        /// 不合规时 400，正文 {"message": 原因}，什么都不存。
        /// </summary>
        [AllowAnonymous]
        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] CustomerRegisterDto newCustomer)
        {
            if (newCustomer == null || !ModelState.IsValid)
            {
                return ApiResults.ModelState(ModelState, nameof(newCustomer));
            }
            if (_context.Users.Any(u => u.UserName == newCustomer.UserName))
            {
                return ApiResults.Message(400, UserNameTakenMessage);
            }

            var user = new AppUser
            {
                UserName = newCustomer.UserName,
                SecurityStamp = System.Guid.NewGuid().ToString(),
            };
            if (!await UserNameIsValidAsync(user))
            {
                return ApiResults.Message(400, InvalidUserNameMessage);
            }
            if (!await PasswordIsValidAsync(user, newCustomer.Password))
            {
                return ApiResults.Message(400, ShortPasswordMessage());
            }

            var role = _context.Roles.Single(r => r.Name == Role.Customer.ToString());
            user.PasswordHash = _passwordHasher.HashPassword(user, newCustomer.Password);
            user.Roles.Add(new AccountUserRole { RoleId = role.Id });

            var customer = new Customer
            {
                FirstName = newCustomer.FirstName,
                LastName = newCustomer.LastName,
                Gender = newCustomer.Gender,
                DateOfBirth = newCustomer.DateOfBirth,
                PhoneNumber = newCustomer.PhoneNumber,
                Email = newCustomer.Email,
                PlaceOfResidence = CustomerMapping.ToAddress(newCustomer.Address),
                User = user,
            };
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();
            return Ok();
        }

        /// <summary>
        /// 寄出包裹。费用由服务器算（忽略客户端传的 Cost），状态固定为 AtClientsLocation，并记一条 ReadyToPickFromSender。
        /// </summary>
        [HttpPost("SendPackage")]
        public IActionResult SendPackage([FromBody] PackageDto package)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.ModelState(ModelState, nameof(package));
            }
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            package.Status = PackageStatus.AtClientsLocation;
            package.Cost = _pricingStrategy.GetCost(package);
            var newPackage = CustomerMapping.ToPackage(package);
            _context.Packages.Add(newPackage);
            customer.Packages.Add(newPackage);
            _context.PackageEvents.Add(new PackageEvent
            {
                Package = newPackage,
                EventType = PackageEventType.ReadyToPickFromSender,
            });
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 改当前客户的资料（地址整体替换，电话、名、姓）。
        /// </summary>
        [HttpPost("UpdateProfile")]
        public IActionResult UpdateProfile([FromBody] CustomerUpdateProfileDto dto)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.ModelState(ModelState, nameof(dto));
            }
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            customer.PlaceOfResidence = CustomerMapping.ToAddress(dto.Address);
            customer.PhoneNumber = dto.PhoneNumber;
            customer.FirstName = dto.FirstName;
            customer.LastName = dto.LastName;
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 排序固定为 Id 降序（忽略客户端传的排序）。
        /// </summary>
        [HttpGet("Packages/Page")]
        public IActionResult PackagesPage([FromQuery] PageQuery query)
        {
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            query.SortProperty = "Id";
            query.SortDirection = ListSortDirection.Descending;
            var dtos = PackagesOfCustomer(customer.Id).Select(CustomerMapping.ToPackageCustomerDto);
            var page = PagingHelper.GetPagedResult(dtos, query);
            foreach (var dto in page.PageCollection)
            {
                dto.StatusDescription = dto.Status.GetDescription();
            }
            return Ok(page);
        }

        [HttpGet("Address")]
        public IActionResult GetAddress()
        {
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            return Ok(new CustomerAddressDto
            {
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Address = CustomerMapping.ToAddressDto(customer.PlaceOfResidence),
            });
        }

        [HttpGet("Profile")]
        public IActionResult Profile()
        {
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            return Ok(new CustomerProfileDto
            {
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Gender = customer.Gender,
                DateOfBirth = customer.DateOfBirth,
                PhoneNumber = customer.PhoneNumber,
                Address = CustomerMapping.ToAddressDto(customer.PlaceOfResidence),
                RankDescription = customer.Rank.GetDescription(),
            });
        }

        /// <summary>
        /// 每个包裹只算一次，日期用寄出那天（ReadyToPickFromSender 的那条历史），后来的事件不影响。
        /// 月份、今年、本周（从周日开始）都按这个日期。没有寄出记录的包裹不算。
        /// 寄出日期先在数据库里取出来，按星期几和月份的分组在内存里做（EF Core 不能翻译 DayOfWeek 分组）。
        /// 行的顺序按包裹编号。
        /// </summary>
        [HttpGet("Packages/Statistics")]
        public IActionResult GetPackageStatistics()
        {
            var customer = LoggedCustomer();
            if (customer == null)
            {
                return BadRequest();
            }
            var now = DateTime.Now;
            var weekStart = now.Date.AddDays(-(int)now.DayOfWeek);
            var year = now.Year;

            var rows = PackagesOfCustomer(customer.Id)
                .Select(p => new
                {
                    PackageId = p.Id,
                    p.Cost,
                    SentOn = _context.PackageEvents
                        .Where(ev => ev.Package.Id == p.Id && ev.EventType == PackageEventType.ReadyToPickFromSender)
                        .Min(ev => (DateTime?)ev.Date),
                })
                .ToList()
                .Where(r => r.SentOn.HasValue)
                .Select(r => new { r.PackageId, r.Cost, Date = r.SentOn.Value })
                .OrderBy(r => r.PackageId)
                .ToList();

            var monthStatistics = rows
                .Where(r => r.Date.Year == year)
                .GroupBy(r => r.Date.Month)
                .Select(g => new MonthStatisticDto
                {
                    Month = g.Key,
                    Cost = g.Sum(r => r.Cost),
                    Count = g.Count(),
                })
                .ToList();
            var weekStatistics = rows
                .Where(r => r.Date >= weekStart)
                .GroupBy(r => r.Date.DayOfWeek)
                .Select(g => new WeekStatisticDto
                {
                    Day = g.Key,
                    Cost = g.Sum(r => r.Cost),
                    Count = g.Count(),
                })
                .ToList();

            return Ok(new CustomerPackageStatisticsDto
            {
                MonthStatistics = monthStatistics,
                WeekStatistics = weekStatistics,
            });
        }

        /// <summary>密码太短的原因。位数跟 Program.cs 里的 RequiredLength 走，现在是 6。</summary>
        private string ShortPasswordMessage() =>
            $"Hasło musi składać się z co najmniej {_userManager.Options.Password.RequiredLength} znaków";

        /// <summary>
        /// 和老的 UserManager.Create 用的是同一批校验器，只是分开跑，好告诉用户是哪一项不对。
        /// </summary>
        private async Task<bool> UserNameIsValidAsync(AppUser user)
        {
            foreach (var validator in _userManager.UserValidators)
            {
                if (!(await validator.ValidateAsync(_userManager, user)).Succeeded)
                {
                    return false;
                }
            }
            return true;
        }

        private async Task<bool> PasswordIsValidAsync(AppUser user, string password)
        {
            foreach (var validator in _userManager.PasswordValidators)
            {
                if (!(await validator.ValidateAsync(_userManager, user, password)).Succeeded)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 当前登录账号对应的客户（按用户名找，照老代码）。
        /// </summary>
        private Customer LoggedCustomer()
        {
            var userName = User.Identity?.Name;
            return _context.Customers.FirstOrDefault(c => c.User.UserName == userName);
        }

        private IQueryable<Package> PackagesOfCustomer(int customerId)
        {
            return _context.Customers
                .Where(c => c.Id == customerId)
                .SelectMany(c => c.Packages);
        }
    }
}
