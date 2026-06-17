using Dapper;
using NicheTranferUtility.Models;
using System.Windows;

namespace NicheTranferUtility
{
    public partial class ProductRepository
    {
        #region Bulk Style Transfer

        public async Task<bool> TransferTagedStyleERPtoRMS(StyleTransferFilter filter, long auditId)
        {
            try
            {
                await _styleServ.ImportSeasonFromERP(filter);
                await _styleServ.InsertAllColorsFromERP(filter);
                await _styleServ.InsertAllSizesFromERP(filter);

                foreach (var style in await _styleServ.GetStylesERP(filter))
                {
                    try
                    {
                        style.Code = style.Code?.Trim().ToLower();
                        int rows   = await _styleServ.InsertStyleIfNotExistsAsync(style);
                        await InsertStyleTransferAuditDetailAsync(auditId, style.Code!, style.Brand, style.Season,
                            rows > 0 ? "Inserted" : "Skipped", "OK");
                    }
                    catch (Exception ex)
                    {
                        await InsertStyleTransferAuditDetailAsync(auditId, style.Code ?? "UNKNOWN",
                            style.Brand, style.Season, "Failed", ex.Message);
                    }
                }

                await _styleServ.TransferStyleItemsAsync(filter);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Style transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        #endregion

        #region Single Style Transfer

        public async Task<bool> TransferSingleStyleERPtoRMS(int styleId, long auditId)
        {
            try
            {
                int rows = await _styleServ.TransferSingleStyleAsync(styleId);
                await InsertStyleTransferAuditDetailAsync(auditId, $"StyleID:{styleId}", null, null,
                    rows > 0 ? "Inserted" : "Skipped", "Single transfer");
                return true;
            }
            catch (Exception ex)
            {
                await InsertStyleTransferAuditDetailAsync(auditId, $"StyleID:{styleId}", null, null, "Failed", ex.Message);
                MessageBox.Show($"Style transfer failed: {ex.Message}", "Error");
                return false;
            }
        }

        #endregion

        #region Audit

        public async Task<long> CreateStyleTransferAuditAsync(StyleTransferFilter filter)
        {
            const string sql = @"
                INSERT INTO StyleTransferAudit (TransferType, FilterType, StartTime, Status, MachineName, UserName)
                VALUES ('Styles', @FilterType, GETDATE(), 'Started', @Machine, @User);
                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            using var conn = _contextDb.CreateUtilityDBConnection();
            return await conn.ExecuteScalarAsync<long>(sql, new
            {
                FilterType = filter.ToString(),
                Machine    = Environment.MachineName,
                User       = Environment.UserName
            });
        }

        public async Task UpdateStyleTransferAuditAsync(long auditId, bool success, string? errorMessage, int totalFound, int totalInserted)
        {
            const string sql = @"
                UPDATE StyleTransferAudit
                SET EndTime = GETDATE(), Status = @Status, ErrorMessage = @ErrorMessage,
                    TotalStylesFound = @Found, TotalStylesInserted = @Inserted
                WHERE AuditId = @AuditId;";

            using var conn = _contextDb.CreateUtilityDBConnection();
            await conn.ExecuteAsync(sql, new
            {
                AuditId      = auditId,
                Status       = success ? "Success" : "Failed",
                ErrorMessage = errorMessage,
                Found        = totalFound,
                Inserted     = totalInserted
            });
        }

        public async Task InsertStyleTransferAuditDetailAsync(long auditId, string styleCode, string? brand, string? season, string status, string? remarks)
        {
            const string sql = @"
                INSERT INTO StyleTransferAuditDetails (AuditId, StyleCode, Brand, Season, TransferStatus, Remarks)
                VALUES (@AuditId, @StyleCode, @Brand, @Season, @Status, @Remarks);";

            using var conn = _contextDb.CreateUtilityDBConnection();
            await conn.ExecuteAsync(sql, new { AuditId = auditId, StyleCode = styleCode, Brand = brand, Season = season, Status = status, Remarks = remarks });
        }

        #endregion
    }
}
