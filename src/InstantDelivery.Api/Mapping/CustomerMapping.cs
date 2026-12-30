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
        /// AddressDto -> Address，对应老的 AutoMapperConfig（null 进 null 出）。
        /// </summary>
        public static Address ToAddress(AddressDto dto)
        {
            if (dto == null)
            {
                return null;
            }
            return new Address
            {
                City = dto.City,
                Street = dto.Street,
                Number = dto.Number,
                PostalCode = dto.PostalCode,
                State = dto.State,
                Country = dto.Country,
            };
        }

        /// <summary>
        /// PackageDto -> Package，对应老代码的 Mapper.Map&lt;Package&gt;(dto)。
        /// 不复制 Id：老的 EF6 会忽略客户端传来的 Id，EF Core 会把它插进自增列而报错，所以编号由数据库生成（写法同 PackagesController.Register）。
        /// Sender、Recipient 照老的复制。费用和状态由调用方设置（老代码先设再映射，这里结果一样）。
        /// </summary>
        public static Package ToPackage(PackageDto dto)
        {
            return new Package
            {
                Weight = dto.Weight,
                Height = dto.Height,
                Width = dto.Width,
                Length = dto.Length,
                Cost = dto.Cost,
                Status = dto.Status,
                Sender = dto.Sender,
                Recipient = dto.Recipient,
                ShippingAddress = ToAddress(dto.ShippingAddress),
            };
        }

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
