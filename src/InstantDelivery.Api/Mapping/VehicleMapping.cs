using System;
using System.Linq.Expressions;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Vehicles;

namespace InstantDelivery.Api.Mapping
{
    /// <summary>
    /// Vehicle -> VehicleDto，对应老的 AutoMapperConfig 里 Vehicle -> VehicleDto 的规则。
    /// VehicleModel 可能为空（外键 SetNull），所以每个字段都先判空，和老的 AutoMapper 一样给默认值。
    /// 查询里直接 Select(ToDto)；单个对象用 Map（同一个表达式编译后的委托）。
    /// 调用方要 Include(v => v.VehicleModel)，否则没有 lazy loading，字段会是默认值。
    /// </summary>
    public static class VehicleMapping
    {
        public static readonly Expression<Func<Vehicle, VehicleDto>> ToDto = v => new VehicleDto
        {
            Id = v.Id,
            RegistrationNumber = v.RegistrationNumber,
            VehicleModelId = v.VehicleModel != null ? v.VehicleModel.Id : 0,
            Brand = v.VehicleModel != null ? v.VehicleModel.Brand : null,
            Model = v.VehicleModel != null ? v.VehicleModel.Model : null,
            Payload = v.VehicleModel != null ? v.VehicleModel.Payload : 0,
            AvailableSpaceX = v.VehicleModel != null ? v.VehicleModel.AvailableSpaceX : 0,
            AvailableSpaceY = v.VehicleModel != null ? v.VehicleModel.AvailableSpaceY : 0,
            AvailableSpaceZ = v.VehicleModel != null ? v.VehicleModel.AvailableSpaceZ : 0,
        };

        private static readonly Func<Vehicle, VehicleDto> Compiled = ToDto.Compile();

        public static VehicleDto Map(Vehicle vehicle) => Compiled(vehicle);
    }
}
