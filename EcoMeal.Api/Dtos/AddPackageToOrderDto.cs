using System.ComponentModel.DataAnnotations;

namespace EcoMeal.Api.Dtos
{
    public class AddPackageToOrderDto
    {
        public Guid? OrderID { get; set; }

        public Guid? UserID { get; set; }

        [Required]
        public Guid PackageID { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; } = 1;
    }
}
