namespace InstantDelivery.Domain.Entities
{
    /// <summary>
    /// Relacja użytkownik–rola (tabela AspNetUserRoles)
    /// </summary>
    public class AccountUserRole
    {
        public string UserId { get; set; }

        public string RoleId { get; set; }
    }
}
