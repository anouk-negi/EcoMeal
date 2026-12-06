using System.ComponentModel.DataAnnotations;

namespace EcoMeal.Api.Dtos
{
    public class BusinessPostDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string? Name { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
        [StringLength(300, MinimumLength = 3)]
        public string? Address { get; set; }

        [Url]
        public string? ImageURL { get; set; }

        public Guid BusinessType { get; set; }

        [Range(-90, 90)]
        public double? Latitude { get; set; }

        [Range(-180, 180)]
        public double? Longitude { get; set; }
    }
}
