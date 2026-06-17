using Dapper;
using NicheMuhanCoporateApi;
using NicheTranferUtility;
using NicheTranferUtility.Models;

namespace NicheTranferUtility.Services.Serv
{
    public class GetSalesOrderERPDataServ
    {
        private readonly DapperHelper _context;

        public GetSalesOrderERPDataServ(DapperHelper dapperHelper)
        {
            _context = dapperHelper;
        }

        private static string GetTagWhereClause(StyleTransferFilter filter)
        {
            return filter switch
            {
                StyleTransferFilter.Tagged   => "WHERE so.Tag = True",
                StyleTransferFilter.Untagged => "WHERE so.Tag = False",
                StyleTransferFilter.All      => "",
                _                            => ""
            };
        }

        #region SO Headers

        public async Task<IEnumerable<tbl_Import_PO>> GetSalesOrdersFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT
                    so.GarmentSalesOrderId AS PONo,
                    so.Date               AS OrderDate,
                    so.Date               AS ShipDate
                FROM tblGarmentSalesOrder so
                {whereClause}
                ORDER BY so.GarmentSalesOrderId DESC";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_PO>(query);
        }

        public async Task<tbl_Import_PO?> GetSalesOrderByIdFromERP(int salesOrderId)
        {
            const string query = @"
                SELECT
                    so.GarmentSalesOrderId AS PONo,
                    so.Date               AS OrderDate,
                    so.Date               AS ShipDate
                FROM tblGarmentSalesOrder so
                WHERE so.GarmentSalesOrderId = @SalesOrderId";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryFirstOrDefaultAsync<tbl_Import_PO>(query, new { SalesOrderId = salesOrderId });
        }

        public async Task InsertSOIfNotExistsAsync(tbl_Import_PO so, string issueLocation, string receivingLocation)
        {
            const string query = @"
                INSERT INTO tbl_Import_PO
                (
                    PUID, Version, SystemFlag_Active, OwnerUID,
                    SupplierCode, Venodr_PO_No, PONo,
                    ReceivingLocation, IssuedLocation, BilltoLocation,
                    OrderDate, ShipDate, CancelDate, Notes
                )
                SELECT
                    0, 0, 0, 0,
                    @SupplierCode, @Venodr_PO_No, @PONo,
                    @ReceivingLocation, @IssuedLocation, @BilltoLocation,
                    @OrderDate, @ShipDate, @CancelDate, @Notes
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM tbl_Import_PO WHERE PONo = @PONo
                );";

            using var connection = _context.CreateRMSConnection();
            await connection.ExecuteAsync(query, new
            {
                SupplierCode      = so.SupplierCode ?? "Yeronga School",
                Venodr_PO_No      = so.Venodr_PO_No,
                so.PONo,
                ReceivingLocation = receivingLocation,
                IssuedLocation    = issueLocation,
                BilltoLocation    = receivingLocation,
                so.OrderDate,
                so.ShipDate,
                so.CancelDate,
                so.Notes
            });
        }

        #endregion

        #region SO Lines
        // NOTE: The line items table name below (tblGarmentSalesOrderQtysMatrix) follows the
        // same naming pattern as the invoice lines table (tblInvoiceQtysMatrix).
        // Update if your ERP uses a different table name.

        public async Task<IEnumerable<tbl_Import_POLine>> GetSOLinesFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT DISTINCT
                    m.UniqueID          AS UID,
                    0                   AS PUID,
                    0                   AS Version,
                    0                   AS SystemFlagActive,
                    0                   AS OwnerUID,
                    so.GarmentSalesOrderId AS PO_No,
                    so.DeliveryName     AS IssuedLocation,
                    g.stylenumber       AS StyleCode,
                    m.Cost1             AS Cost,
                    m.Price1            AS Retail,
                    c.colour            AS ColorCode,
                    m.Qty1  AS S1,  m.Qty2  AS S2,  m.Qty3  AS S3,  m.Qty4  AS S4,
                    m.Qty5  AS S5,  m.Qty6  AS S6,  m.Qty7  AS S7,  m.Qty8  AS S8,
                    m.Qty9  AS S9,  m.Qty10 AS S10, m.Qty11 AS S11, m.Qty12 AS S12,
                    m.Qty13 AS S13, m.Qty14 AS S14, m.Qty15 AS S15, m.Qty16 AS S16,
                    m.Qty17 AS S17, m.Qty18 AS S18,
                    NULL AS LineNotes
                FROM
                    (((tblGarmentSalesOrder AS so
                    INNER JOIN tblGarmentSalesOrderQtysMatrix AS m ON so.GarmentSalesOrderId = m.GarmentSalesOrderId)
                    INNER JOIN tblGarments AS g ON m.StyleID = g.StyleID)
                    INNER JOIN tblColours AS c ON m.ColourID = c.ColourID)
                {whereClause}";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_POLine>(query);
        }

        public async Task<IEnumerable<tbl_Import_POLine>> GetSOLinesByIdFromERP(int salesOrderId)
        {
            const string query = @"
                SELECT DISTINCT
                    m.UniqueID          AS UID,
                    0                   AS PUID,
                    0                   AS Version,
                    0                   AS SystemFlagActive,
                    0                   AS OwnerUID,
                    so.GarmentSalesOrderId AS PO_No,
                    so.DeliveryName     AS IssuedLocation,
                    g.stylenumber       AS StyleCode,
                    m.Cost1             AS Cost,
                    m.Price1            AS Retail,
                    c.colour            AS ColorCode,
                    m.Qty1  AS S1,  m.Qty2  AS S2,  m.Qty3  AS S3,  m.Qty4  AS S4,
                    m.Qty5  AS S5,  m.Qty6  AS S6,  m.Qty7  AS S7,  m.Qty8  AS S8,
                    m.Qty9  AS S9,  m.Qty10 AS S10, m.Qty11 AS S11, m.Qty12 AS S12,
                    m.Qty13 AS S13, m.Qty14 AS S14, m.Qty15 AS S15, m.Qty16 AS S16,
                    m.Qty17 AS S17, m.Qty18 AS S18,
                    NULL AS LineNotes
                FROM
                    (((tblGarmentSalesOrder AS so
                    INNER JOIN tblGarmentSalesOrderQtysMatrix AS m ON so.GarmentSalesOrderId = m.GarmentSalesOrderId)
                    INNER JOIN tblGarments AS g ON m.StyleID = g.StyleID)
                    INNER JOIN tblColours AS c ON m.ColourID = c.ColourID)
                WHERE so.GarmentSalesOrderId = @SalesOrderId";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_POLine>(query, new { SalesOrderId = salesOrderId });
        }

        public async Task InsertSOLineIfNotExistsAsync(tbl_Import_POLine line)
        {
            const string query = @"
                INSERT INTO tbl_Import_POLine
                (
                    PUID, Version, SystemFlag_Active, OwnerUID,
                    PO_No, IssuedLocation, StyleCode, ColorCode,
                    Cost, Retail,
                    S1, S2, S3, S4, S5, S6, S7, S8, S9, S10,
                    S11, S12, S13, S14, S15, S16, S17, S18, S19, S20,
                    LineNotes
                )
                SELECT
                    0, 0, 0, 0,
                    @PO_No, @IssuedLocation, @StyleCode, @ColorCode,
                    @Cost, @Retail,
                    @S1, @S2, @S3, @S4, @S5, @S6, @S7, @S8, @S9, @S10,
                    @S11, @S12, @S13, @S14, @S15, @S16, @S17, @S18, @S19, @S20,
                    @LineNotes
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM tbl_Import_POLine
                    WHERE PO_No = @PO_No AND StyleCode = @StyleCode AND ColorCode = @ColorCode
                );";

            using var connection = _context.CreateRMSConnection();
            await connection.ExecuteAsync(query, line);
        }

        #endregion

        #region Bulk & Single orchestration

        public async Task InsertAllSOsFromERP(StyleTransferFilter filter, string issueLocation, string receivingLocation)
        {
            var orders = await GetSalesOrdersFromERP(filter);
            foreach (var so in orders)
                await InsertSOIfNotExistsAsync(so, issueLocation, receivingLocation);
        }

        public async Task InsertAllSOLinesFromERP(StyleTransferFilter filter)
        {
            var lines = await GetSOLinesFromERP(filter);
            foreach (var line in lines)
            {
                line.StyleCode = line.StyleCode?.Trim().ToLower();
                line.ColorCode = line.ColorCode?.Trim();
                await InsertSOLineIfNotExistsAsync(line);
            }
        }

        public async Task InsertSingleSOAndLinesFromERP(int salesOrderId, string issueLocation, string receivingLocation)
        {
            var so = await GetSalesOrderByIdFromERP(salesOrderId);
            if (so == null) return;

            await InsertSOIfNotExistsAsync(so, issueLocation, receivingLocation);

            var lines = await GetSOLinesByIdFromERP(salesOrderId);
            foreach (var line in lines)
            {
                line.StyleCode = line.StyleCode?.Trim().ToLower();
                line.ColorCode = line.ColorCode?.Trim();
                await InsertSOLineIfNotExistsAsync(line);
            }
        }

        #endregion
    }
}
