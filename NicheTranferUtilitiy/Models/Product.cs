namespace NicheTranferUtility
{
    public class Location
    {
        public int LocationId { get; set; }
        public string LocationName { get; set; } = string.Empty;
    }

    public class SalesOrder
    {
        public int GarmentSalesOrderId { get; set; }
        public string? GarmentSalesOrderNumber { get; set; }
        public DateTime Date { get; set; }
        public string? DeliveryName { get; set; }
        public bool Tag { get; set; }
    }

    public class StyleItem
    {
        public int StyleID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? Desc1 { get; set; }
        public string? Brand { get; set; }
        public string? Season { get; set; }
    }

    public class Invoice
    {
        public int InvoiceID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string? DeliveryName { get; set; }
    }
}
