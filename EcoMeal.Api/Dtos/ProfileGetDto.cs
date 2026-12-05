namespace EcoMeal.Api.Dtos
{
    public class ProfileGetDto
    {
        public Guid UserID { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? RoleName { get; set; }

        // Customer data
        public IEnumerable<OrderGetDto> CustomerPastOrders { get; set; } = Array.Empty<OrderGetDto>();

        // Business owner data: one entry per business the user owns
        public IEnumerable<BusinessProfileDto> Businesses { get; set; } = Array.Empty<BusinessProfileDto>();
    }
}
