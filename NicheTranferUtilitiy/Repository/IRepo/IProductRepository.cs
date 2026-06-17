using NicheTranferUtility.Models;

namespace NicheTranferUtility
{
    public interface IProductRepository
    {
        // ERP lookups
        Task<IEnumerable<Season>>     GetSeasonFromERP();
        Task<IEnumerable<PricePoint>> GetPricePointsFromERP();
        Task<IEnumerable<Order>>      GetOrdersFromERP();
        Task<IEnumerable<Invoice>>    GetInvoicesForSelectionAsync();
        Task<IEnumerable<StyleItem>>  GetStyleItemsForDropdownAsync();

        // Counts
        Task<StyleCountInfo>    GetStyleCountInfoFromERP();
        Task<OrderCountInfo>    GetOrderCountInfoFromERP();
        Task<InvoiceCountInfo>  GetInvoiceCountInfoFromERP();

        // Style transfer
        Task<bool> TransferTagedStyleERPtoRMS(StyleTransferFilter filter, long auditId);
        Task<bool> TransferSingleStyleERPtoRMS(int styleId, long auditId);

        // Sales Order transfer
        Task<bool> TransferSalesOrdersERPtoRMS(StyleTransferFilter filter, string issueLocation, string receivingLocation);
        Task<bool> TransferSingleSalesOrderERPtoRMS(int salesOrderId, string issueLocation, string receivingLocation);

        // Invoice transfer
        Task<bool> TransferTagedInvoiceERPtoRMS(StyleTransferFilter filter, string issueLocation, string receivingLocation, string retailPrice, string costPrice);
        Task<bool> TransferSingleInvoiceERPtoRMS(int invoiceId, string issueLocation, string receivingLocation);

        // RMS locations
        Task<IEnumerable<string>> GetReceiveingLocationsFromRMS();
        Task<IEnumerable<string>> GetIssueLocationsFromRMS();

        // Audit
        Task<long> CreateStyleTransferAuditAsync(StyleTransferFilter filter);
        Task UpdateStyleTransferAuditAsync(long auditId, bool success, string? errorMessage, int totalFound, int totalInserted);
    }
}
