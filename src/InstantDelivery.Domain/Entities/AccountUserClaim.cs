namespace InstantDelivery.Domain.Entities
{
    /// <summary>
    /// Claim użytkownika (tabela AspNetUserClaims)
    /// </summary>
    public class AccountUserClaim
    {
        public int Id { get; set; }

        public string UserId { get; set; }

        public string ClaimType { get; set; }

        public string ClaimValue { get; set; }
    }
}
