namespace EcoMeal.Api.Dtos
{
    public class BusinessProfileDto
    {
        public Guid ID { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Address { get; set; }
        public string? ImageURL { get; set; }
        public IEnumerable<OrderGetDto> PendingOrders { get; set; } = Array.Empty<OrderGetDto>();
        public IEnumerable<OrderGetDto> PastOrders { get; set; } = Array.Empty<OrderGetDto>();
    }
}