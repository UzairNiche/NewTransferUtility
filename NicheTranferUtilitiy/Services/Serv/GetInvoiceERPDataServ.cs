using Dapper;
using NicheMuhanCoporateApi;
using NicheTranferUtility.Models;

namespace NicheTranferUtility.Services.Serv
{
    public class GetInvoiceERPDataServ
    {
        private readonly DapperHelper _context;

        public GetInvoiceERPDataServ(DapperHelper dapperHelper)
        {
            _context = dapperHelper;
        }

        private static string GetTagWhereClause(StyleTransferFilter filter)
        {
            return filter switch
            {
                StyleTransferFilter.Tagged   => "WHERE i.Tag = True",
                StyleTransferFilter.Untagged => "WHERE i.Tag = False",
                StyleTransferFilter.All      => "",
                _                            => ""
            };
        }

        #region Invoice Header

        public async Task<IEnumerable<tbl_Import_PO>> GetInvoiceFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter)
                .Replace("i.Tag", "Tag");   // header query has no alias

            var query = $@"
                SELECT
                    invoiceNumber AS Pono,
                    date          AS OrderDate,
                    date          AS ShipDate
                FROM tblInvoice
                {whereClause}";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_PO>(query);
        }
        public async Task InsertInvoiceIfNotExistsAsync(tbl_Import_PO invoice,string issueLocation,string receivingLocation)
        {
                            const string query = @"
                        INSERT INTO tbl_Import_PO
                        (
                            PUID,
                            Version,
                            SystemFlag_Active,
                            OwnerUID,
                            SupplierCode,
                            Venodr_PO_No,
                            PONo,
                            ReceivingLocation,
                            IssuedLocation,
                            BilltoLocation,
                            OrderDate,
                            ShipDate,
                            CancelDate,
                            Notes
                        )
                        SELECT
                            0,
                            0,
                            0,
                            0,
                            @SupplierCode,
                            @Venodr_PO_No,
                            @PONo,
                            @ReceivingLocation,
                            @IssuedLocation,
                            @BilltoLocation,
                            @OrderDate,
                            @ShipDate,
                            @CancelDate,
                            @Notes
                        WHERE NOT EXISTS
                        (
                            SELECT 1
                            FROM tbl_Import_PO
                            WHERE PONo = @PONo
                        );
                    ";

            using var connection = _context.CreateRMSConnection();
            await connection.ExecuteAsync(query, new
            {
                SupplierCode = invoice.SupplierCode ?? "Yeronga School",
                invoice.Venodr_PO_No,
                invoice.PONo,
                ReceivingLocation = receivingLocation,
                IssuedLocation = issueLocation,
                BilltoLocation = receivingLocation,
                invoice.OrderDate,
                invoice.ShipDate,
                invoice.CancelDate,
                invoice.Notes
            });
        }

        public async Task InsertAllInvoiceFromERP(StyleTransferFilter filter, string issueLocation, string receivingLocation)
        {
            var invoices = await GetInvoiceFromERP(filter);
            foreach (var invoice in invoices)
                await InsertInvoiceIfNotExistsAsync(invoice, issueLocation, receivingLocation);
        }


        //public async Task InsertInvoiceInRMSAsync(tbl_Import_PO invoice, string issueLocation, string recevingLocation)
        //{
        //    const string query = @"INSERT INTO tbl_Import_PO
        //                            (Pono)
        //                          VALUES
        //                            (@Pono)";
        //    var connection = _context.CreateRMSConnection();
        //    await connection.ExecuteAsync(query, new
        //    {
        //       invoice.SupplierCode = "Yeronga School",
        //        invoice.PONo,
        //        invoice.IssuedLocation = issueLocation,
        //        invoice.ReceivingLocation = recevingLocation,
        //        invoice.BilltoLocation = recevingLocation,
        //        invoice.OrderDate,
        //        invoice.ShipDate,
        //    });
        //}

        #endregion

        #region PO Line (Invoice Lines)


        public async Task<IEnumerable<tbl_Import_POLine>> GetPOLinesFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);

            var query = $@"
                SELECT DISTINCT
                    m.UniqueID          AS UID,
                    0                   AS PUID,
                    0                   AS Version,
                    0                   AS SystemFlagActive,
                    0                   AS OwnerUID,
                    i.InvoiceNumber     AS PO_No,
                    i.DeliveryName      AS IssuedLocation,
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
                    (((tblInvoice AS i
                    INNER JOIN tblInvoiceQtysMatrix AS m ON i.InvoiceID = m.InvoiceID)
                    INNER JOIN tblGarments AS g ON m.StyleID = g.StyleID)
                    INNER JOIN tblColours AS c ON m.ColourID = c.ColourID)
                {whereClause}";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_POLine>(query);
        }


        public async Task InsertPOLineIfNotExistsAsync(tbl_Import_POLine line)
        {
            const string query = @"
                        INSERT INTO tbl_Import_POLine
                        (
                            PUID,
                            Version,
                            SystemFlag_Active,
                            OwnerUID,
                            PO_No,
                            IssuedLocation,
                            StyleCode,
                            ColorCode,
                            Cost,
                            Retail,
                            S1, S2, S3, S4, S5,
                            S6, S7, S8, S9, S10,
                            S11, S12, S13, S14, S15,
                            S16, S17, S18, S19, S20,
                            LineNotes
                        )
                        SELECT
                            0, 0, 0, 0,
                            @PO_No,
                            @IssuedLocation,
                            @StyleCode,
                            @ColorCode,
                            @Cost,
                            @Retail,
                            @S1, @S2, @S3, @S4, @S5,
                            @S6, @S7, @S8, @S9, @S10,
                            @S11, @S12, @S13, @S14, @S15,
                            @S16, @S17, @S18, @S19, @S20,
                            @LineNotes
                        WHERE NOT EXISTS
                        (
                            SELECT 1
                            FROM tbl_Import_POLine
                            WHERE
                                PO_No = @PO_No
                                AND StyleCode = @StyleCode
                                AND ColorCode = @ColorCode
                        );
                    ";

            using var connection = _context.CreateRMSConnection();
            await connection.ExecuteAsync(query, line);
        }
        public async Task InsertAllPOLinesFromERP(StyleTransferFilter filter)
        {
            var lines = await GetPOLinesFromERP(filter);
            foreach (var line in lines)
            {
                line.StyleCode = line.StyleCode?.Trim().ToLower();
                line.ColorCode = line.ColorCode?.Trim();
                await InsertPOLineIfNotExistsAsync(line);
            }
        }

        #endregion

        #region Single Invoice

        public async Task<tbl_Import_PO?> GetInvoiceByIdFromERP(int invoiceId)
        {
            const string query = @"
                SELECT
                    invoiceNumber AS Pono,
                    date          AS OrderDate,
                    date          AS ShipDate
                FROM tblInvoice
                WHERE InvoiceID = @InvoiceId";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryFirstOrDefaultAsync<tbl_Import_PO>(query, new { InvoiceId = invoiceId });
        }

        public async Task<IEnumerable<tbl_Import_POLine>> GetPOLinesByInvoiceIdFromERP(int invoiceId)
        {
            const string query = @"
                SELECT DISTINCT
                    m.UniqueID          AS UID,
                    0                   AS PUID,
                    0                   AS Version,
                    0                   AS SystemFlagActive,
                    0                   AS OwnerUID,
                    i.InvoiceNumber     AS PO_No,
                    i.DeliveryName      AS IssuedLocation,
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
                    (((tblInvoice AS i
                    INNER JOIN tblInvoiceQtysMatrix AS m ON i.InvoiceID = m.InvoiceID)
                    INNER JOIN tblGarments AS g ON m.StyleID = g.StyleID)
                    INNER JOIN tblColours AS c ON m.ColourID = c.ColourID)
                WHERE i.InvoiceID = @InvoiceId";

            using var connection = _context.CreateERPConnection();
            return await connection.QueryAsync<tbl_Import_POLine>(query, new { InvoiceId = invoiceId });
        }

        public async Task InsertSingleInvoiceAndLinesFromERP(int invoiceId, string issueLocation, string receivingLocation)
        {
            var invoice = await GetInvoiceByIdFromERP(invoiceId);
            if (invoice == null) return;

            await InsertInvoiceIfNotExistsAsync(invoice, issueLocation, receivingLocation);

            var lines = await GetPOLinesByInvoiceIdFromERP(invoiceId);
            foreach (var line in lines)
            {
                line.StyleCode = line.StyleCode?.Trim().ToLower();
                line.ColorCode = line.ColorCode?.Trim();
                await InsertPOLineIfNotExistsAsync(line);
            }
        }

        #endregion
    }
}
