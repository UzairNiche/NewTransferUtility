using Dapper;
using NicheMuhanCoporateApi;
using NicheTranferUtility.Models;
using NicheTranferUtility.Services.Serv;

namespace NicheTranferUtility
{
    // Transfer logic lives in two companion partial files:
    //   ProductRepository.StyleTransfer.cs  – style transfer + audit
    //   ProductRepository.OrderTransfer.cs  – sales order + invoice transfer
    public partial class ProductRepository : IProductRepository
    {
        private readonly IDapperHelper _contextDb;
        private readonly GetStyleERPDataServ _styleServ;
        private readonly GetInvoiceERPDataServ _invoiceServ;
        private readonly GetSalesOrderERPDataServ _soServ;

        public ProductRepository(IDapperHelper dapper)
        {
            _contextDb   = dapper;
            var d        = (DapperHelper)dapper;
            _styleServ   = new GetStyleERPDataServ(d);
            _invoiceServ = new GetInvoiceERPDataServ(d);
            _soServ      = new GetSalesOrderERPDataServ(d);
        }

        #region ERP Dropdown Queries

        public async Task<IEnumerable<Season>> GetSeasonFromERP()
        {
            const string sql = "SELECT seasonID, season, description, companyid FROM tblSeason";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryAsync<Season>(sql);
        }

        public async Task<IEnumerable<PricePoint>> GetPricePointsFromERP()
        {
            const string sql = "SELECT PricePointID, PricePointDescription FROM tblPricePoint";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryAsync<PricePoint>(sql);
        }

        public async Task<IEnumerable<Order>> GetOrdersFromERP()
        {
            const string sql = @"
                SELECT TOP 200 GarmentSalesOrderId, GarmentSalesORderNumber, Date, DeliveryName
                FROM tblGarmentSalesOrder
                ORDER BY GarmentSalesORderNumber DESC";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryAsync<Order>(sql);
        }

        public async Task<IEnumerable<Invoice>> GetInvoicesForSelectionAsync()
        {
            const string sql = @"
                SELECT TOP 200 InvoiceID, InvoiceNumber, Date, DeliveryName
                FROM tblInvoice
                ORDER BY InvoiceNumber DESC";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryAsync<Invoice>(sql);
        }

        public async Task<IEnumerable<StyleItem>> GetStyleItemsForDropdownAsync()
            => await _styleServ.GetStyleItemsForDropdownAsync();

        #endregion

        #region Record Counts

        public async Task<StyleCountInfo> GetStyleCountInfoFromERP()
        {
            const string sql = @"
                SELECT Count(*) AS AllStyleCount,
                       Sum(Abs([Tag])) AS TaggedStyleCount,
                       Count(*) - Sum(Abs([Tag])) AS UnTaggedStyleCount
                FROM tblGarments;";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryFirstAsync<StyleCountInfo>(sql);
        }

        public async Task<OrderCountInfo> GetOrderCountInfoFromERP()
        {
            const string sql = @"
                SELECT Count(*) AS AllOrderCount,
                       Sum(Abs([Tag])) AS TaggedOrderCount,
                       Count(*) - Sum(Abs([Tag])) AS UnTaggedOrderCount
                FROM tblGarmentSalesOrder;";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryFirstAsync<OrderCountInfo>(sql);
        }

        public async Task<InvoiceCountInfo> GetInvoiceCountInfoFromERP()
        {
            const string sql = @"
                SELECT Count(*) AS AllInvoiceCount,
                       Sum(Abs([Tag])) AS TaggedInvoiceCount,
                       Count(*) - Sum(Abs([Tag])) AS UnTaggedInvoiceCount
                FROM tblInvoice;";
            using var conn = _contextDb.CreateERPConnection();
            return await conn.QueryFirstAsync<InvoiceCountInfo>(sql);
        }

        #endregion

        #region RMS Location Dropdowns

        public async Task<IEnumerable<string>> GetReceiveingLocationsFromRMS()
        {
            const string sql = "SELECT Name FROM tbl_System_Location WHERE Name <> 'HeadOffice' ORDER BY Name;";
            using var conn = _contextDb.CreateRMSConnection();
            return await conn.QueryAsync<string>(sql);
        }

        public async Task<IEnumerable<string>> GetIssueLocationsFromRMS()
        {
            const string sql = "SELECT Name FROM tbl_System_Location WHERE Name <> 'Sutherland';";
            using var conn = _contextDb.CreateRMSConnection();
            return await conn.QueryAsync<string>(sql);
        }

        #endregion
    }
}
