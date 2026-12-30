using System.Linq;
using System.Security.Claims;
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

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 包裹的只读端点（批 5）。写操作（Register、MarkAsDelivered、Assign 等）在以后各批。
    /// 类上是 [Authorize]，只有 Cost 和 {id}/History 是匿名可调的。
    /// </summary>
    [Authorize]
    [Route("Packages")]
    public class PackagesController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;
        private readonly IPricingStrategy _pricingStrategy;

        public PackagesController(InstantDeliveryContext context, IPricingStrategy pricingStrategy)
        {
            _context = context;
            _pricingStrategy = pricingStrategy;
        }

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
        /// 当前账号没有关联员工时，返回全部包裹（照老代码的 bug，保留）。
        /// </summary>
        [HttpGet("LoggedEmployee/Page")]
        public IActionResult GetPageForLoggedEmployee([FromQuery] PageQuery query, string id = "",
            PackageStatusFilter status = PackageStatusFilter.All)
        {
            IQueryable<Package> packages = _context.Packages;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = _context.Employees.FirstOrDefault(e => e.User.Id == userId);
            if (employee != null)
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
    }
}
