using System;
using System.Linq;
using System.Linq.Expressions;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model.Employees;
using InstantDelivery.Model.Vehicles;

namespace InstantDelivery.Api.Mapping
{
    /// <summary>
    /// Employee -> 各种 EmployeeDto，对应老的 AutoMapperConfig 里 Employee 的规则。
    /// EmployeeDto.Role 老规则里没有来源，这里不填；Employees/Page 按账号角色单独填。
    /// 没有 lazy loading：Packages、Vehicle 要在查询里 Select 出来，单个对象要先 Include。
    /// </summary>
    public static class EmployeeMapping
    {
        public static readonly Expression<Func<Employee, EmployeeDto>> ToDto = e => new EmployeeDto
        {
            Id = e.Id,
            FirstName = e.FirstName,
            Gender = e.Gender,
            LastName = e.LastName,
            DateOfBirth = e.DateOfBirth,
            PhoneNumber = e.PhoneNumber,
            Email = e.Email,
            Pesel = e.Pesel,
            Comments = e.Comments,
            Salary = e.Salary,
            HireDate = e.HireDate,
        };

        public static readonly Expression<Func<Employee, EmployeePackagesDto>> ToPackagesDto = e => new EmployeePackagesDto
        {
            Id = e.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Packages = e.Packages.Select(p => new InstantDelivery.Model.Packages.PackageDto
            {
                Id = p.Id,
                Weight = p.Weight,
                Height = p.Height,
                Width = p.Width,
                Length = p.Length,
                Cost = p.Cost,
                Status = p.Status,
                ShippingAddress = new InstantDelivery.Model.AddressDto
                {
                    City = p.ShippingAddress.City,
                    Country = p.ShippingAddress.Country,
                    Number = p.ShippingAddress.Number,
                    PostalCode = p.ShippingAddress.PostalCode,
                    State = p.ShippingAddress.State,
                    Street = p.ShippingAddress.Street,
                },
                Sender = p.Sender,
                Recipient = p.Recipient,
            }).ToList(),
        };

        // 规则与 VehicleMapping.ToDto 相同（EF 查询里不能直接调用它，所以这里展开写）
        public static readonly Expression<Func<Employee, EmployeeVehicleDto>> ToVehiclesDto = e => new EmployeeVehicleDto
        {
            Id = e.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Vehicle = e.Vehicle == null ? null : new VehicleDto
            {
                Id = e.Vehicle.Id,
                RegistrationNumber = e.Vehicle.RegistrationNumber,
                VehicleModelId = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.Id : 0,
                Brand = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.Brand : null,
                Model = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.Model : null,
                Payload = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.Payload : 0,
                AvailableSpaceX = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.AvailableSpaceX : 0,
                AvailableSpaceY = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.AvailableSpaceY : 0,
                AvailableSpaceZ = e.Vehicle.VehicleModel != null ? e.Vehicle.VehicleModel.AvailableSpaceZ : 0,
            },
        };

        private static readonly Func<Employee, EmployeeDto> Compiled = ToDto.Compile();

        public static EmployeeDto Map(Employee employee) => Compiled(employee);
    }
}
