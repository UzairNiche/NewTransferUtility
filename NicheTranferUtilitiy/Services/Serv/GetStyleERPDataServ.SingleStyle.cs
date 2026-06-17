using Dapper;
using NicheTranferUtility.Models;

namespace NicheTranferUtility.Services.Serv
{
    public partial class GetStyleERPDataServ
    {
        #region Single Style Pipeline

        public async Task<int> TransferSingleStyleAsync(int styleId)
        {
            await ImportSeasonByStyleIdFromERP(styleId);
            await InsertColorsByStyleIdFromERP(styleId);
            await InsertSizesByStyleIdFromERP(styleId);

            var style = await GetStyleByIdERP(styleId);
            if (style == null) return 0;

            style.Code = style.Code?.Trim().ToLower();
            int rowsAffected = await InsertStyleIfNotExistsAsync(style);

            var items = (await GetStyleItemsByIdERP(styleId)).ToList();
            foreach (var item in items)
            {
                item.StyleCode      = item.StyleCode?.Trim().ToLower();
                item.ColorGroupName = "GarmentColours";
            }
            await InsertStyleItemsAsync(items);

            return rowsAffected;
        }

        #endregion

        #region Single Style ERP Reads

        private async Task ImportSeasonByStyleIdFromERP(int styleId)
        {
            const string query = @"
                SELECT TOP 1
                    s.season      AS Code,
                    s.description AS Description
                FROM tblGarments tg
                INNER JOIN tblSeason s ON s.seasonId = tg.seasonId
                WHERE tg.StyleID = @StyleId
                ORDER BY s.seasonId;";

            using var conn = _context.CreateERPConnection();
            var season = await conn.QueryFirstOrDefaultAsync<tbl_Import_Seasons>(query, new { StyleId = styleId });
            if (season == null || string.IsNullOrWhiteSpace(season.Code)) return;
            if (!await SeasonExistsAsync(season.Code))
                await InsertSeasonAsync(season);
        }

        private async Task InsertColorsByStyleIdFromERP(int styleId)
        {
            const string query = @"
                SELECT DISTINCT
                    tg.StyleID,
                    tg.StyleNumber,
                    gs.colourwayid,
                    cl.colour AS ColorCode,
                    cl.colour AS ColorDesc
                FROM ((tblGarments AS tg
                INNER JOIN tblGarmentSizes AS gs ON gs.styleId   = tg.styleId)
                INNER JOIN tblColours AS cl       ON cl.colourId  = gs.colourwayid)
                WHERE tg.StyleID = @StyleId;";

            using var conn = _context.CreateERPConnection();
            var colors = await conn.QueryAsync<tbl_Import_Colors>(query, new { StyleId = styleId });
            foreach (var color in colors)
                if (!await ColorExistsAsync(color.ColorCode))
                    await InsertColorAsync(color);
        }

        private async Task InsertSizesByStyleIdFromERP(int styleId)
        {
            // MS Access TRANSFORM does not support OleDb parameters inside PIVOT/WHERE;
            // styleId is a validated int so inline substitution is safe here.
            var query = $@"
                TRANSFORM FIRST(X.sizeLabel) AS SizeValue
                SELECT X.GroupName
                FROM
                (
                    SELECT
                        sw.sizeway  AS GroupName,
                        sw.sizewayId,
                        sz.sizeLabel,
                        sz.sizeId,
                        (
                            SELECT COUNT(*)
                            FROM tblSizes AS s2
                            WHERE s2.sizeId < sz.sizeId
                              AND EXISTS (
                                  SELECT 1
                                  FROM tblGarmentSizes AS gs2
                                  INNER JOIN tblGarments AS tg2 ON tg2.StyleID = gs2.StyleID
                                  WHERE gs2.sizeId = s2.sizeId
                                    AND tg2.sizewayId1 = sw.sizewayId
                              )
                        ) + 1 AS SeqNum
                    FROM
                        ((tblGarments AS tg
                        INNER JOIN tblSizeways AS sw       ON sw.sizewayId = tg.sizewayId1)
                        INNER JOIN tblGarmentSizes AS gs   ON gs.StyleID   = tg.StyleID)
                        INNER JOIN tblSizes AS sz           ON sz.sizeId    = gs.sizeId
                    WHERE tg.StyleID = {styleId}
                    GROUP BY sw.sizeway, sw.sizewayId, sz.sizeLabel, sz.sizeId
                ) AS X
                GROUP BY X.GroupName
                PIVOT ""S"" & X.SeqNum
                IN (""S1"",""S2"",""S3"",""S4"",""S5"",""S6"",""S7"",""S8"",""S9"",""S10"",
                    ""S11"",""S12"",""S13"",""S14"",""S15"",""S16"",""S17"",""S18"",""S19"",""S20"");";

            using var conn = _context.CreateERPConnection();
            var sizes = await conn.QueryAsync<tbl_Import_SizesP>(query);
            foreach (var size in sizes)
            {
                size.GroupName = size.GroupName?.Trim().ToLower();
                await InsertSizeRowIfNotExistsAsync(size);
            }
        }

        private async Task<tbl_Import_Styles?> GetStyleByIdERP(int styleId)
        {
            const string query = @"
                SELECT
                    tg.StyleID,
                    tg.Stylenumber          AS Code,
                    tg.Garment              AS Desc1,
                    gl.Label                AS Brand,
                    sw.sizeway              AS SizePGroupName,
                    s.season                AS Season,
                    gd.categoryDescription  AS Department,
                    gc.categoryDescription  AS Class,
                    s.season                AS SubClass
                FROM
                    ((((tblGarments AS tg
                    INNER JOIN tblGarmentLabels AS gl    ON gl.LabelId    = tg.LabelId)
                    INNER JOIN tblSizeways AS sw          ON sw.sizewayId  = tg.sizewayId1)
                    INNER JOIN tblSeason AS s             ON s.seasonId    = tg.seasonId)
                    INNER JOIN tblGarmentCategories AS gc ON gc.categoryId = tg.categoryId)
                    INNER JOIN tblGarmentCategories AS gd ON gd.categoryId = tg.DepartmentId
                WHERE tg.StyleID = @StyleId;";

            using var conn = _context.CreateERPConnection();
            return await conn.QueryFirstOrDefaultAsync<tbl_Import_Styles>(query, new { StyleId = styleId });
        }

        private async Task<IEnumerable<tbl_Import_Products>> GetStyleItemsByIdERP(int styleId)
        {
            const string query = @"
                SELECT DISTINCT
                    0                           AS uid,
                    0                           AS PUID,
                    0                           AS VERSION,
                    0                           AS [SystemFlag_Active],
                    0                           AS [OwnerUID],
                    tg.Stylenumber              AS StyleCode,
                    tg.garment                  AS Desc1,
                    ''                          AS [SizePGroupName],
                    s.SizeLabel                 AS SizePCode,
                    ''                          AS [ColorGroupName],
                    cl.colour                   AS ColorCode,
                    'Yeronga School'            AS [SupplierCode],
                    ''                          AS [SupplierName],
                    gd.categoryDescription      AS Department,
                    tgc.tOTALcOST1              AS COST,
                    TGC.wHOLESALEpRICE1         AS RETAIL,
                    gs.Barcode                  AS UPC,
                    gs.Barcode                  AS PLU,
                    ''                          AS [SizeSGroupName],
                    ''                          AS SIIZESCODE,
                    gl.Label                    AS BRAND,
                    gc.categoryDescription      AS [Class],
                    'Default'                   AS [SubClass],
                    tblSeason.season            AS SeasonCode,
                    TGC.wHOLESALEpRICE1         AS MSRP,
                    0                           AS MARKUP,
                    0                           AS QTY1,
                    ''                          AS DESC2,
                    0                           AS WEIGHT
                FROM
                    (((((((
                    tblGarmentSizes AS gs
                    INNER JOIN tblGarments AS tg         ON tg.StyleID     = gs.styleId)
                    INNER JOIN tblColours cl              ON cl.colourId    = gs.colourwayid)
                    INNER JOIN tblSizes AS s              ON s.SizeId       = gs.sizeID)
                    INNER JOIN tblGarmentCategories AS gd ON gd.CategoryId  = tg.DepartmentId)
                    INNER JOIN tblGarmentLabels gl        ON gl.LabelId     = tg.LabelId)
                    INNER JOIN tblSeason                  ON tblSeason.SeasonID = tg.SeasonID)
                    INNER JOIN tblGarmentCategories AS gc ON gc.CategoryId  = tg.CategoryId)
                    INNER JOIN TBLGARMENTCOLOURS AS TGC   ON TGC.STYLEID    = TG.STYLEID
                WHERE tg.StyleID = @StyleId;";

            using var conn = _context.CreateERPConnection();
            return await conn.QueryAsync<tbl_Import_Products>(query, new { StyleId = styleId });
        }

        #endregion
    }
}
