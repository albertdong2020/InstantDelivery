using InstantDelivery.Common.Enums;
using System.Linq;
using InstantDelivery.Api.Http;
using InstantDelivery.Api.Mapping;
using InstantDelivery.Api.Paging;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Paging;
using InstantDelivery.Model.Vehicles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 车辆：读（Get、Page、Models、Available/Page）和写（新增、改、删、新增型号）。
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

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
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

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Page")]
        public IActionResult GetPage([FromQuery] PageQuery query, string registrationNumber = "",
            string model = "", string brand = "")
        {
            var vehicles = ApplyFilters(_context.Vehicles, registrationNumber, brand, model);
            var dtos = vehicles.Select(VehicleMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Models")]
        public IActionResult GetModels()
        {
            return Ok(_context.VehicleModels.ToList());
        }

        /// <summary>
        /// 没有分配给任何员工的车。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpGet("Available/Page")]
        public IActionResult GetAllAvailable([FromQuery] PageQuery query)
        {
            var vehicles = _context.Vehicles
                .Include(v => v.VehicleModel)
                .Where(v => !_context.Employees.Any(e => e.Vehicle.Id == v.Id));
            var dtos = vehicles.Select(VehicleMapping.ToDto);
            return Ok(PagingHelper.GetPagedResult(dtos, query));
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost]
        public IActionResult Post([FromBody] AddVehicleDto newVehicle)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            var model = _context.VehicleModels.Find(newVehicle.VehicleModelId);
            // 不复制 AddVehicleDto.Id：EF6 会忽略它，EF Core 会把它插进自增列而报错
            var vehicle = new Vehicle
            {
                RegistrationNumber = newVehicle.RegistrationNumber,
                VehicleModel = model,
            };
            _context.Vehicles.Add(vehicle);
            _context.SaveChanges();
            return Ok();
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPost("Models")]
        public IActionResult PostVehicleModel([FromBody] AddVehicleModelDto newVehicleModel)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            var vehicleModel = new VehicleModel
            {
                Brand = newVehicleModel.Brand,
                Model = newVehicleModel.Model,
                Payload = newVehicleModel.Payload,
                AvailableSpaceX = newVehicleModel.AvailableSpaceX,
                AvailableSpaceY = newVehicleModel.AvailableSpaceY,
                AvailableSpaceZ = newVehicleModel.AvailableSpaceZ,
            };
            _context.VehicleModels.Add(vehicleModel);
            _context.SaveChanges();
            return Ok(vehicleModel.Id);
        }

        /// <summary>
        /// 改车。型号要带出来（Include）：改的是现有的 VehicleModel，同型号的车会一起变。
        /// 老代码（AutoMapper）在型号没带出来时会新建一个型号，这里只在型号为空时才新建。
        /// </summary>
        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpPut]
        public IActionResult Put([FromBody] VehicleDto vehicle)
        {
            if (!ModelState.IsValid)
            {
                return ApiResults.Empty(400);
            }
            var oldVehicle = _context.Vehicles
                .Include(v => v.VehicleModel)
                .SingleOrDefault(v => v.Id == vehicle.Id);
            if (oldVehicle == null)
            {
                return NotFound();
            }
            oldVehicle.RegistrationNumber = vehicle.RegistrationNumber;
            if (oldVehicle.VehicleModel == null)
            {
                oldVehicle.VehicleModel = new VehicleModel();
            }
            var model = oldVehicle.VehicleModel;
            model.Brand = vehicle.Brand;
            model.Model = vehicle.Model;
            model.Payload = vehicle.Payload;
            model.AvailableSpaceX = vehicle.AvailableSpaceX;
            model.AvailableSpaceY = vehicle.AvailableSpaceY;
            model.AvailableSpaceZ = vehicle.AvailableSpaceZ;
            _context.SaveChanges();
            return Ok();
        }

        [Authorize(Roles = nameof(Role.AdministrativeEmployee))]
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var vehicle = _context.Vehicles.Find(id);
            if (vehicle == null)
            {
                return NotFound();
            }
            _context.Vehicles.Remove(vehicle);
            _context.SaveChanges();
            return Ok();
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
