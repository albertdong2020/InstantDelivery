using System;
using System.Linq.Expressions;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model;
using InstantDelivery.Model.Customers;
using InstantDelivery.Model.Packages;

namespace InstantDelivery.Api.Mapping
{
    /// <summary>
    /// Customer / Package -> 客户相关 DTO，对应老的 AutoMapperConfig。
    /// PackageCustomerDto.StatusDescription 不能在 SQL 里翻译，由控制器在分页后填。
    /// </summary>
    public static class CustomerMapping
    {
        public static readonly Expression<Func<Package, PackageCustomerDto>> ToPackageCustomerDto = p => new PackageCustomerDto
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

        /// <summary>
        /// Address -> AddressDto（内存里做，没有地址就是 null，和老的 AutoMapper 一样）。
        /// </summary>
        public static AddressDto ToAddressDto(Address address)
        {
            if (address == null)
            {
                return null;
            }
            return new AddressDto
            {
                City = address.City,
                Country = address.Country,
                Number = address.Number,
                PostalCode = address.PostalCode,
                State = address.State,
                Street = address.Street,
            };
        }
    }
}
