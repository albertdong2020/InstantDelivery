using System.IO;
using System.Globalization;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using InstantDelivery.Api.Accounts;
using InstantDelivery.Api.Email;
using InstantDelivery.Api.Http;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Api.Pricing;
using InstantDelivery.Common.Enums;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Employees;
using InstantDelivery.Model.Packages;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 包裹端点。读的端点（批 5）和写的端点（批 7：Register、Assign、MarkAsDelivered、
    /// DetachPackageFromEmployee、Delete、AvailableEmployees/Page）都在这里。
    /// 类上是 [Authorize]，只有 Cost 和 {id}/History 是匿名可调的。
    /// </summary>
    [Authorize]
    [Route("Packages")]
    public class PackagesController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;
        private readonly IPricingStrategy _pricingStrategy;
        private readonly AssignedPackageMailer _mailer;

        public PackagesController(InstantDeliveryContext context, IPricingStrategy pricingStrategy,
            AssignedPackageMailer mailer)
        {
            _context = context;
            _pricingStrategy = pricingStrategy;
            _mailer = mailer;
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            var package = _context.Packages
                .Where(p => p.Id == id)
                .Select(PackageMapping.ToDto)
                .FirstOrDefault();
            if (package == null)
            {
                return NotFound();
            }
            return Ok(package);
        }

        /// <summary>
        /// 不用登录（网站的“追踪包裹”页面用）。没有事件就是 404。
        /// </summary>
        [AllowAnonymous]
        [HttpGet("{id}/History")]
        public IActionResult GetHistory(int id)
        {
            var events = _context.PackageEvents
                .Where(pe => pe.Package.Id == id)
                .OrderByDescending(pe => pe.Date)
                .Select(pe => new PackageEventDto { Date = pe.Date, EventType = pe.EventType })
                .ToList();
            if (events.Count == 0)
            {
                return NotFound();
            }
            return Ok(events);
        }

        /// <summary>
        /// 没有负责人时是 200 和空正文，不是 404。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("{id}/Employee")]
        public IActionResult GetAssignedEmployee(int id)
        {
            var employee = _context.Employees
                .Where(e => e.Packages.Any(p => p.Id == id))
                .FirstOrDefault();
            if (employee == null)
            {
                return Ok();
            }
            return Ok(EmployeeMapping.Map(employee));
        }

        /// <summary>
        /// 员工编号不是数字，或者员工不存在，都不筛选（照老代码）。
        /// status 不认识的值由模型绑定忽略，取默认值 All。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Employee/Page")]
        public IActionResult GetPage([FromQuery] PageQuery query, string id = "",
            PackageStatusFilter status = PackageStatusFilter.All, string employeeId = "")
        {
            IQueryable<Package> packages = _context.Packages;
            if (!string.IsNullOrEmpty(employeeId)
                && int.TryParse(employeeId, out var numericEmployeeId)
                && _context.Employees.Any(e => e.Id == numericEmployeeId))
            {
                packages = PackagesOfEmployee(numericEmployeeId);
            }
            packages = ApplyFilters(packages, id, status);
            var dtos = packages.Select(PackageMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        /// <summary>
        /// 当前账号没有关联员工时，返回空的一页（pageCount 为 0），不再返回全部包裹。
        /// </summary>
        [Authorize(Roles = nameof(Role.Courier))]
        [HttpGet("LoggedEmployee/Page")]
        public IActionResult GetPageForLoggedEmployee([FromQuery] PageQuery query, string id = "",
            PackageStatusFilter status = PackageStatusFilter.All)
        {
            IQueryable<Package> packages = _context.Packages;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = _context.Employees.FirstOrDefault(e => e.User.Id == userId);
            if (employee == null)
            {
                packages = packages.Where(p => false);
            }
            else
            {
                packages = PackagesOfEmployee(employee.Id);
            }
            packages = ApplyFilters(packages, id, status);
            var dtos = packages.Select(PackageMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [AllowAnonymous]
        [HttpGet("Cost")]
        public IActionResult GetPackageCost([FromQuery] PackageDto package)
        {
            return Ok(_pricingStrategy.GetCost(package));
        }

        /// <summary>
        /// 登记包裹：状态固定为 InWarehouse，费用由服务端算，Id 由数据库给。
        /// 校验不过是 400 和空正文。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("Register")]
        public IActionResult Register([FromBody] PackageDto package)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            package.Status = PackageStatus.InWarehouse;
            package.Cost = _pricingStrategy.GetCost(package);
            var newPackage = new Package
            {
                Weight = package.Weight,
                Height = package.Height,
                Width = package.Width,
                Length = package.Length,
                Cost = package.Cost,
                Status = package.Status,
                Sender = package.Sender,
                Recipient = package.Recipient,
                ShippingAddress = new Address
                {
                    City = package.ShippingAddress?.City,
                    Street = package.ShippingAddress?.Street,
                    Number = package.ShippingAddress?.Number,
                    PostalCode = package.ShippingAddress?.PostalCode,
                    State = package.ShippingAddress?.State,
                    Country = package.ShippingAddress?.Country,
                },
            };
            _context.Packages.Add(newPackage);
            _context.PackageEvents.Add(new PackageEvent
            {
                EventType = PackageEventType.RegisteredInWarehouse,
                Package = newPackage,
            });
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 把包裹交给员工（正文是员工编号）。包裹或员工不存在时老代码是 500（照录），什么都不存。
        /// 保存后给员工发邮件（收件地址为空就不发）。
        /// </summary>
        [BufferRequestBody]
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("Assign/{packageId:int}")]
        public async Task<IActionResult> AssignPackage(int packageId)
        {
            var employeeId = await ReadNumberBodyAsync();
            var package = _context.Packages.Find(packageId);
            var employee = _context.Employees
                .Include(e => e.Packages)
                .FirstOrDefault(e => e.Id == employeeId);
            if (package == null || employee == null)
            {
                // 照录老代码：老的直接用 null，抛空引用异常，框架回 500；这里明确抛出，效果相同。
                throw new InvalidOperationException("包裹或员工不存在（老代码在这里是 500，照录）。");
            }
            package.Status = PackageStatus.InDelivery;
            employee.Packages.Add(package);
            _context.PackageEvents.Add(new PackageEvent
            {
                Employee = employee,
                Package = package,
                EventType = PackageEventType.HandedToCourier,
            });
            _context.SaveChanges();
            await _mailer.SendAssignedAsync(employee);
            return Ok();
        }

        /// <summary>
        /// 没有负责人：400，状态不保存。包裹不存在：404。
        /// 正文是包裹编号。
        /// </summary>
        [BufferRequestBody]
        [Authorize(Roles = nameof(Role.AdministrativeEmployee) + "," + nameof(Role.Courier))]
        [HttpPost("MarkAsDelivered")]
        public async Task<IActionResult> MarkAsDelivered()
        {
            var packageId = await ReadNumberBodyAsync();
            var package = _context.Packages.Find(packageId);
            if (package == null)
            {
                return NotFound();
            }
            var owner = _context.Employees
                .Include(e => e.Packages)
                .FirstOrDefault(e => e.Packages.Any(p => p.Id == package.Id));
            if (owner == null)
            {
                return ApiResults.Empty(400);
            }
            if (!CanOperateOn(owner))
            {
                return NotFound();
            }
            package.Status = PackageStatus.Delivered;
            _context.PackageEvents.Add(new PackageEvent
            {
                Package = package,
                Employee = owner,
                EventType = PackageEventType.Delivered,
            });
            owner.Packages.Remove(package);
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 员工的包裹里要有 Vehicle，载重加上这件包裹不超过车的 Payload。
        /// 照录老代码的 bug：手上没有别的包裹的员工不出现。
        /// 老代码里 SQL 的 SUM 对空集合是 NULL，比较不成立，所以没有别的包裹的员工被排除了。
        /// EF Core 的 Sum 对空集合是 0，会把他们放进来，所以这里明确要求“至少有一个别的包裹”。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("AvailableEmployees/Page")]
        public IActionResult GetAvailableEmployeesPage(int packageId, [FromQuery] PageQuery query)
        {
            var package = _context.Packages.Find(packageId);
            var employees = _context.Employees
                .Where(e => e.Vehicle != null
                    && e.Packages.Any(p => p.Id != packageId) // 照录：没有别的包裹就不出现
                    && (double)(e.Packages.Where(p => p.Id != packageId).Sum(p => p.Weight) + package.Weight)
                        < e.Vehicle.VehicleModel.Payload)
                .Select(EmployeeMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(employees, query));
        }

        /// <summary>
        /// 删除包裹。不写 PackageHistory（老代码也不写）。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var package = _context.Packages.Find(id);
            if (package == null)
            {
                return NotFound();
            }
            _context.Packages.Remove(package);
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 员工交还包裹（正文是包裹编号）。包裹不存在、或者没有员工持有：404。
        /// </summary>
        [BufferRequestBody]
        [Authorize(Roles = nameof(Role.AdministrativeEmployee) + "," + nameof(Role.Courier))]
        [HttpPost("DetachPackageFromEmployee")]
        public async Task<IActionResult> DetachPackageFromEmployee()
        {
            var packageId = await ReadNumberBodyAsync();
            var package = _context.Packages.Find(packageId);
            if (package == null)
            {
                return NotFound();
            }
            var employee = _context.Employees
                .Include(e => e.Packages)
                .FirstOrDefault(e => e.Packages.Any(p => p.Id == packageId));
            if (employee == null)
            {
                return NotFound();
            }
            if (!CanOperateOn(employee))
            {
                return NotFound();
            }
            employee.Packages.Remove(package);
            package.Status = PackageStatus.NoticeLeft;
            _context.PackageEvents.Add(new PackageEvent
            {
                Employee = employee,
                Package = package,
                EventType = PackageEventType.NoticeLeft,
            });
            _context.SaveChanges();
            return Ok();
        }

        /// <summary>
        /// 行政员工可以操作任何包裹；快递员只能操作自己手上的（持有人就是他关联的员工）。
        /// 账号没有关联员工时，不是他的。
        /// </summary>
        private bool CanOperateOn(Employee holder)
        {
            if (User.IsInRole(nameof(Role.AdministrativeEmployee)))
            {
                return true;
            }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var myEmployeeId = _context.Employees
                .Where(e => e.User.Id == userId)
                .Select(e => (int?)e.Id)
                .FirstOrDefault();
            return myEmployeeId.HasValue && myEmployeeId.Value == holder.Id;
        }

        /// <summary>
        /// 确认入库：客户在网站寄的包裹到了仓库。老系统没有这一步，包裹会卡在“在客户处”（2026-12-30 决定补上）。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("{id:int}/CheckIn")]
        public IActionResult CheckIn(int id) => MoveToWarehouse(id, PackageStatus.AtClientsLocation);

        /// <summary>
        /// 退回仓库：留了通知单的包裹回到仓库，之后可以重新分配。同上，老系统没有。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("{id:int}/ReturnToWarehouse")]
        public IActionResult ReturnToWarehouse(int id) => MoveToWarehouse(id, PackageStatus.NoticeLeft);

        /// <summary>
        /// 只有正处在 from 状态的包裹才能进仓库，否则 400，什么都不改。
        /// 历史沿用“已登记入库”：加新的事件类型会改变批 1 的契约。
        /// </summary>
        private IActionResult MoveToWarehouse(int id, PackageStatus from)
        {
            var package = _context.Packages.Find(id);
            if (package == null)
            {
                return NotFound();
            }
            if (package.Status != from)
            {
                return ApiResults.Empty(400);
            }
            package.Status = PackageStatus.InWarehouse;
            _context.PackageEvents.Add(new PackageEvent
            {
                Package = package,
                EventType = PackageEventType.RegisteredInWarehouse,
            });
            _context.SaveChanges();
            return Ok();
        }

        private IQueryable<Package> PackagesOfEmployee(int employeeId)
        {
            return _context.Employees
                .Where(e => e.Id == employeeId)
                .SelectMany(e => e.Packages);
        }

        private static IQueryable<Package> ApplyFilters(IQueryable<Package> source, string id, PackageStatusFilter status)
        {
            var result = source;
            if (!string.IsNullOrEmpty(id))
            {
                result = result.Where(p => p.Id.ToString().StartsWith(id));
            }
            if (status == PackageStatusFilter.InDelivery)
            {
                result = result.Where(p => p.Status == PackageStatus.InDelivery || p.Status == PackageStatus.NoticeLeft);
            }
            else if (status == PackageStatusFilter.Delivered)
            {
                result = result.Where(p => p.Status == PackageStatus.Delivered);
            }
            else if (status == PackageStatusFilter.New)
            {
                result = result.Where(p => p.Status == PackageStatus.InWarehouse || p.Status == PackageStatus.AtClientsLocation);
            }
            else if (status == PackageStatusFilter.ToPickUp)
            {
                result = result.Where(p => p.Status == PackageStatus.ToPickUp);
            }
            return result;
        }

        /// <summary>
        /// 正文只有一个数字。老的桌面客户端发表单（"=5"），其他人发 JSON（"5"）。两种都收。
        /// 读不出数字时当 0，和老代码一样（之后按 0 去查，查不到）。
        /// </summary>
        private async Task<int> ReadNumberBodyAsync()
        {
            Request.Body.Position = 0; // 资源过滤器已经打开了缓冲（见 BufferRequestBodyAttribute）
            using var reader = new StreamReader(Request.Body, leaveOpen: true);
            var text = Uri.UnescapeDataString((await reader.ReadToEndAsync()).Trim()).Trim();
            if (text.StartsWith("="))
            {
                text = text.Substring(1).Trim();
            }
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : 0;
        }
    }
}
