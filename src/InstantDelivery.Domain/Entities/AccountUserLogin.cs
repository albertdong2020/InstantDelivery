namespace InstantDelivery.Domain.Entities
{
    /// <summary>
    /// Zewnętrzne logowanie użytkownika (tabela AspNetUserLogins)
    /// </summary>
    public class AccountUserLogin
    {
        public string LoginProvider { get; set; }

        public string ProviderKey { get; set; }

        public string UserId { get; set; }
    }
}
