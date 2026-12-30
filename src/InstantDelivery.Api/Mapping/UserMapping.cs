using System;
using System.Linq.Expressions;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Model;

namespace InstantDelivery.Api.Mapping
{
    /// <summary>
    /// Employee -> UserDto，对应老的 AutoMapperConfig 里 Employee -> UserDto。
    /// Role 不在这里填：老代码分页之后从角色表取第一个角色。
    /// </summary>
    public static class UserMapping
    {
        public static readonly Expression<Func<Employee, UserDto>> ToDto = e => new UserDto
        {
            UserName = e.User.UserName,
            Id = e.User.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Email = e.Email,
        };
    }
}
