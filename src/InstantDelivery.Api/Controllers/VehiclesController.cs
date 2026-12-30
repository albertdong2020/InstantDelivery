using System.Linq;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Domain;
using InstantDelivery.Model.Paging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 车辆：只迁了 3 个只读端点（Get、Page、Models）。写操作在以后各批。
    /// </summary>
    [Authorize]
    [Route("Vehicles")]
    public class VehiclesController : ControllerBase
    {
        private readonly InstantDeliveryContext _context;

        public VehiclesController(InstantDeliveryContext context)
        {
            _context = context;
        }

        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            var vehicle = _context.Vehicles
                .Include(v => v.VehicleModel)
                .SingleOrDefault(v => v.Id == id);
            if (vehicle == null)
            {
                return NotFound();
            }
            return Ok(VehicleMapping.Map(vehicle));
        }

        [HttpGet("Page")]
        public IActionResult GetPage([FromQuery] PageQuery query, string registrationNumber = "",
            string model = "", string brand = "")
        {
            var vehicles = ApplyFilters(_context.Vehicles, registrationNumber, brand, model);
            var dtos = vehicles.Select(VehicleMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [HttpGet("Models")]
        public IActionResult GetModels()
        {
            return Ok(_context.VehicleModels.ToList());
        }

        private static IQueryable<Vehicle> ApplyFilters(IQueryable<Vehicle> source,
            string registrationNumber, string brand, string model)
        {
            var result = source;
            if (!string.IsNullOrEmpty(registrationNumber))
            {
                result = result.Where(v => v.RegistrationNumber.StartsWith(registrationNumber));
            }
            if (!string.IsNullOrEmpty(brand))
            {
                result = result.Where(v => v.VehicleModel.Brand.StartsWith(brand));
            }
            if (!string.IsNullOrEmpty(model))
            {
                result = result.Where(v => v.VehicleModel.Model.StartsWith(model));
            }
            return result;
        }
    }
}
