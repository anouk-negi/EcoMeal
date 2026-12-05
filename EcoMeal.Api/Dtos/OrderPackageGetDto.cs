namespace EcoMeal.Api.Dtos
{
    public class OrderPackageGetDto
    {
        public Guid OrderID { get; set; }
        public Guid PackageID { get; set; }
        public string? PackageName { get; set; }
        public string? ImageURL { get; set; }
        public double UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }
    }
}
