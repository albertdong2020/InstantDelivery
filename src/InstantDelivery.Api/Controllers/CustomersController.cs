using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Common.Extensions;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Customers;
using InstantDelivery.Model.Paging;
using InstantDelivery.Model.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 客户的只读端点（批 5）：Packages/Page、Packages/Statistics、Address、Profile。
    /// 写操作（Register、SendPackage、UpdateProfile）在以后各批。
    /// 没有登录客户（找不到当前账号的客户）时返回 400 和空正文，照老代码。
    /// </summary>
    [Authorize]
    [Route("Customers")]
    public class CustomersController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;

        public CustomersController(InstantDeliveryContext context)
        {
            _context = context;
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
        /// 只算今年（按事件的月份）和本周（从周日开始，到现在为止之后的事件也算，照老代码）。
        /// 每条“包裹-事件”算一次：同一个包裹有几条事件就被算几次，费用和数量都是这样（照老代码）。
        /// 事件先在数据库里筛出来，按星期几和月份的分组在内存里做（EF Core 不能翻译 DayOfWeek 分组）。
        /// 行的顺序按包裹编号、事件编号，和老代码的连接顺序一致，分组的先后也就一致。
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
                .SelectMany(p => _context.PackageEvents
                    .Where(ev => ev.Package.Id == p.Id && (ev.Date.Year == year || ev.Date >= weekStart))
                    .Select(ev => new { PackageId = p.Id, EventId = ev.Id, ev.Date, p.Cost }))
                .OrderBy(r => r.PackageId)
                .ThenBy(r => r.EventId)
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
