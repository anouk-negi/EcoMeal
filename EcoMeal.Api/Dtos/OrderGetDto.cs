namespace EcoMeal.Api.Dtos
{
    public class OrderGetDto
    {
        public Guid ID { get; set; }
        public Guid UserID { get; set; }
        public Guid BusinessID { get; set; }
        public string? BusinessName { get; set; }
        public string? BusinessAddress { get; set; }
        public Guid StatusID { get; set; }
        public string? StatusName { get; set; }
        public double TotalPrice => Packages.Sum(p => p.UnitPrice * p.Quantity);
        public List<OrderPackageGetDto> Packages { get; set; } = new();
    }
}
