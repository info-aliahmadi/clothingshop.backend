using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Common.Core.Models
{
    public class AddressModel
    {
        public int Id { get; set; }

        [MaxLength(InputLengthLimits.AddressTitle)]
        public string Title { get; set; }

        public int UserId { get; set; }

        public int CountryId { get; set; }

        public string CountryName { get; set; }

        public int StateProvinceId { get; set; }

        public string StateProvinceName { get; set; }

        [MaxLength(InputLengthLimits.AddressCity)]
        public string City { get; set; }

        [MaxLength(InputLengthLimits.AddressCounty)]
        public string County { get; set; }

        [MaxLength(InputLengthLimits.AddressLine)]
        public string Address1 { get; set; }

        [MaxLength(InputLengthLimits.AddressZip)]
        public string ZipPostalCode { get; set; }

        [MaxLength(InputLengthLimits.Phone)]
        public string PhoneNumber { get; set; }

        [MaxLength(40)]
        public string GeoLocation { get; set; }

        public DateTime CreatedOnUtc { get; set; }

        public bool IsDefault { get; set; }

        public int Orders { get; set; }
    }
}
