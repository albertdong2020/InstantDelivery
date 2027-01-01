using InstantDelivery.Common.Enums;
using System.Linq;
using InstantDelivery.Domain;
using InstantDelivery.Model.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 统计（批 5）：Finance、General。税率和老代码一样。
    /// </summary>
    [Authorize]
    [Route("Statistics")]
    public class StatisticsController : ControllerBase
    {
        private const decimal PackageTax = 0.25m;
        private const decimal SalaryTax = 0.4m;

        private readonly InstantDeliveryContext _context;

        public StatisticsController(InstantDeliveryContext context)
        {
            _context = context;
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Finance")]
        public IActionResult Finance()
        {
            decimal totalPackagesValue = _context.Packages.Sum(p => p.Cost);
            decimal totalSalaries = _context.Employees.Sum(e => e.Salary);
            var statistics = new FinancialStatisticsDto
            {
                TotalPackagesValue = totalPackagesValue,
                TotalTaxes = Taxes(totalPackagesValue, totalSalaries),
                TotalEmployeesSalaries = totalSalaries,
            };
            return Ok(statistics);
        }

        /// <summary>
        /// 包裹数量按“恰好 1 个员工”和“0 个员工”分类；有 2 个或更多员工的包裹两边都不算（照老代码）。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("General")]
        public IActionResult General()
        {
            var statistics = new GeneralStatisticsDto
            {
                AllPackagesCount = _context.Packages.Count(),
                EmployeesCount = _context.Employees.Count(),
                AllVehiclesCount = _context.Vehicles.Count(),
                AssignedPackages = _context.Packages.Count(p =>
                    _context.Employees.Count(e => e.Packages.Any(x => x.Id == p.Id)) == 1),
                UnassignedPackages = _context.Packages.Count(p =>
                    _context.Employees.Count(e => e.Packages.Any(x => x.Id == p.Id)) == 0),
                UsedVehicles = _context.Vehicles.Count(v =>
                    _context.Employees.Count(e => e.Vehicle.Id == v.Id) == 1),
                UnusedVehicles = _context.Vehicles.Count(v =>
                    _context.Employees.Count(e => e.Vehicle.Id == v.Id) == 0),
            };
            return Ok(statistics);
        }

        private static decimal Taxes(decimal valueOfPackages, decimal employeesSalaries)
        {
            return valueOfPackages * PackageTax + employeesSalaries * SalaryTax;
        }
    }
}
