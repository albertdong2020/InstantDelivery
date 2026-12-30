using System;

namespace InstantDelivery.Domain.Entities
{
    /// <summary>
    /// Rola użytkownika (tabela AspNetRoles)
    /// </summary>
    public class AccountRole
    {
        public AccountRole()
        {
            Id = Guid.NewGuid().ToString();
        }

        public string Id { get; set; }

        public string Name { get; set; }
    }
}
