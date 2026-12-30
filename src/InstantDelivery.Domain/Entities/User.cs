using System;
using System.Collections.Generic;

namespace InstantDelivery.Domain.Entities
{
    /// <summary>
    /// Klasa reprezentująca użytkownika (tabela AspNetUsers).
    /// Mapuje tylko kolumny, które już istnieją w starym schemacie.
    /// </summary>
    public class User
    {
        public User()
        {
            Id = Guid.NewGuid().ToString();
        }

        public string Id { get; set; }

        public string UserName { get; set; }

        public string PasswordHash { get; set; }

        public string SecurityStamp { get; set; }

        public string Email { get; set; }

        public bool EmailConfirmed { get; set; }

        public string PhoneNumber { get; set; }

        public bool PhoneNumberConfirmed { get; set; }

        public bool TwoFactorEnabled { get; set; }

        public DateTime? LockoutEndDateUtc { get; set; }

        public bool LockoutEnabled { get; set; }

        public int AccessFailedCount { get; set; }

        public ICollection<AccountUserRole> Roles { get; set; } = new HashSet<AccountUserRole>();

        public ICollection<AccountUserClaim> Claims { get; set; } = new HashSet<AccountUserClaim>();

        public ICollection<AccountUserLogin> Logins { get; set; } = new HashSet<AccountUserLogin>();
    }
}
