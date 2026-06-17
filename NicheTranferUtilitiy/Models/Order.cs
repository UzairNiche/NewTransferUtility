namespace NicheTranferUtility.Models
{
    public class Order
    {
        public int GarmentSalesOrderId { get; set; }
        public string GarmentSalesOrderNumber { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string DeliveryName { get; set; } = string.Empty;
    }
}
