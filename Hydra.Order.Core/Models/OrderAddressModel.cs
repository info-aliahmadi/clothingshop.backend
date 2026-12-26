namespace Hydra.Order.Core.Models
{
    /// <summary>
    /// Address fields needed to show a shipping address on an order.
    /// </summary>
    public class OrderAddressModel
    {
        public string? CountryName { get; set; }

        public string? StateProvinceName { get; set; }

        public string? City { get; set; }

        public string? Address1 { get; set; }

        public string? ZipPostalCode { get; set; }

        public string? PhoneNumber { get; set; }
    }
}
