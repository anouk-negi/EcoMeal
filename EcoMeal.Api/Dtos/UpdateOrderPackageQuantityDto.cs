using System.ComponentModel.DataAnnotations;

namespace EcoMeal.Api.Dtos
{
    public class UpdateOrderPackageQuantityDto
    {
        [Required]
        public Guid OrderID { get; set; }

        [Required]
        public Guid PackageID { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Quantity cannot be negative.")]
        public int Quantity { get; set; }
    }
}
