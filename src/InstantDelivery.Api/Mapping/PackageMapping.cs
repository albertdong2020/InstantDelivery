using System;
using System.Linq.Expressions;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model;
using InstantDelivery.Model.Packages;

namespace InstantDelivery.Api.Mapping
{
    /// <summary>
    /// Package -> PackageDto，对应老的 AutoMapperConfig 里 Package -> PackageDto。
    /// 老规则里 EmployeeId 没有来源，照老的一样不填（golden 里是 null）。
    /// </summary>
    public static class PackageMapping
    {
        public static readonly Expression<Func<Package, PackageDto>> ToDto = p => new PackageDto
        {
            Id = p.Id,
            Weight = p.Weight,
            Height = p.Height,
            Width = p.Width,
            Length = p.Length,
            Cost = p.Cost,
            Status = p.Status,
            ShippingAddress = new AddressDto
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
        };
    }
}
