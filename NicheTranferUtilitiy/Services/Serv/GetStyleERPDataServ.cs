using Dapper;
using NicheMuhanCoporateApi;
using NicheTranferUtility.Models;

namespace NicheTranferUtility.Services.Serv
{
    // Single-style transfer helpers live in GetStyleERPDataServ.SingleStyle.cs
    public partial class GetStyleERPDataServ
    {
        private readonly DapperHelper _context;

        public GetStyleERPDataServ(DapperHelper dapperHelper)
        {
            _context = dapperHelper;
        }

        private static string GetTagWhereClause(StyleTransferFilter filter) => filter switch
        {
            StyleTransferFilter.Tagged   => "WHERE tg.Tag = True",
            StyleTransferFilter.Untagged => "WHERE tg.Tag = False",
            _                            => ""
        };

        #region Season

        public async Task ImportSeasonFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT TOP 1 s.season AS Code, s.description AS Description
                FROM tblGarments tg
                INNER JOIN tblSeason s ON s.seasonId = tg.seasonId
                {whereClause}
                ORDER BY s.seasonId;";

            using var conn = _context.CreateERPConnection();
            var season = await conn.QueryFirstOrDefaultAsync<tbl_Import_Seasons>(query);
            if (season == null || string.IsNullOrWhiteSpace(season.Code)) return;
            if (!await SeasonExistsAsync(season.Code))
                await InsertSeasonAsync(season);
        }

        private async Task<bool> SeasonExistsAsync(string code)
        {
            using var conn = _context.CreateRMSConnection();
            return await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT 1 FROM tbl_Import_Seasons WHERE Code = @Code;", new { Code = code }) != null;
        }

        public async Task<long> InsertSeasonAsync(tbl_Import_Seasons season)
        {
            const string sql = @"
                INSERT INTO tbl_Import_Seasons (PUID, Version, SystemFlag_Active, OwnerUID, Code, Description)
                VALUES (0, 0, 0, 0, @Code, @Description);
                SELECT CAST(SCOPE_IDENTITY() AS bigint);";
            using var conn = _context.CreateRMSConnection();
            return await conn.ExecuteScalarAsync<long>(sql, season);
        }

        #endregion

        #region Colours

        public async Task InsertAllColorsFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT DISTINCT tg.StyleID, tg.StyleNumber, gs.colourwayid,
                                cl.colour AS ColorCode, cl.colour AS ColorDesc
                FROM ((tblGarments AS tg
                INNER JOIN tblGarmentSizes AS gs ON gs.styleId  = tg.styleId)
                INNER JOIN tblColours AS cl       ON cl.colourId = gs.colourwayid)
                {whereClause};";

            using var conn = _context.CreateERPConnection();
            var colors = await conn.QueryAsync<tbl_Import_Colors>(query);
            foreach (var c in colors)
                if (!await ColorExistsAsync(c.ColorCode))
                    await InsertColorAsync(c);
        }

        private async Task<bool> ColorExistsAsync(string? colorCode)
        {
            using var conn = _context.CreateRMSConnection();
            return await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT 1 FROM tbl_Import_Colors WHERE ColorCode = @ColorCode;", new { ColorCode = colorCode }) != null;
        }

        public async Task<long> InsertColorAsync(tbl_Import_Colors color)
        {
            const string sql = @"
                INSERT INTO tbl_Import_Colors (PUID, Version, SystemFlag_Active, OwnerUID, GroupName, ColorCode, ColorDesc)
                VALUES (0, 0, 0, 0, 'GarmentColours', @ColorCode, @ColorDesc);
                SELECT CAST(SCOPE_IDENTITY() AS bigint);";
            using var conn = _context.CreateRMSConnection();
            return await conn.ExecuteScalarAsync<long>(sql, color);
        }

        #endregion

        #region Sizes

        public async Task InsertAllSizesFromERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                TRANSFORM FIRST(X.sizeLabel) AS SizeValue
                SELECT X.GroupName
                FROM (
                    SELECT sw.sizeway AS GroupName, sw.sizewayId, sz.sizeLabel, sz.sizeId,
                           (SELECT COUNT(*) FROM tblSizes AS s2
                            WHERE s2.sizeId < sz.sizeId
                              AND EXISTS (SELECT 1 FROM tblGarmentSizes AS gs2
                                          INNER JOIN tblGarments AS tg2 ON tg2.StyleID = gs2.StyleID
                                          WHERE gs2.sizeId = s2.sizeId AND tg2.sizewayId1 = sw.sizewayId)
                           ) + 1 AS SeqNum
                    FROM ((tblGarments AS tg
                          INNER JOIN tblSizeways AS sw      ON sw.sizewayId = tg.sizewayId1)
                          INNER JOIN tblGarmentSizes AS gs   ON gs.StyleID   = tg.StyleID)
                          INNER JOIN tblSizes AS sz           ON sz.sizeId    = gs.sizeId
                    {whereClause}
                    GROUP BY sw.sizeway, sw.sizewayId, sz.sizeLabel, sz.sizeId
                ) AS X
                GROUP BY X.GroupName
                PIVOT ""S"" & X.SeqNum
                IN (""S1"",""S2"",""S3"",""S4"",""S5"",""S6"",""S7"",""S8"",""S9"",""S10"",
                    ""S11"",""S12"",""S13"",""S14"",""S15"",""S16"",""S17"",""S18"",""S19"",""S20"");";

            using var conn = _context.CreateERPConnection();
            var sizes = await conn.QueryAsync<tbl_Import_SizesP>(query);
            foreach (var s in sizes)
            {
                s.GroupName = s.GroupName?.Trim().ToLower();
                await InsertSizeRowIfNotExistsAsync(s);
            }
        }

        public async Task InsertSizeRowIfNotExistsAsync(tbl_Import_SizesP size)
        {
            const string sql = @"
                INSERT INTO tbl_Import_SizesP
                    (PUID, Version, SystemFlag_Active, OwnerUID, GroupName,
                     S1,S2,S3,S4,S5,S6,S7,S8,S9,S10,S11,S12,S13,S14,S15,S16,S17,S18,S19,S20)
                SELECT 0,0,0,0, @GroupName,
                       @S1,@S2,@S3,@S4,@S5,@S6,@S7,@S8,@S9,@S10,
                       @S11,@S12,@S13,@S14,@S15,@S16,@S17,@S18,@S19,@S20
                WHERE NOT EXISTS (SELECT 1 FROM tbl_Import_SizesP WHERE GroupName = @GroupName);";
            using var conn = _context.CreateRMSConnection();
            await conn.ExecuteAsync(sql, size);
        }

        #endregion

        #region Style Headers

        public async Task<IEnumerable<tbl_Import_Styles>> GetStylesERP(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT tg.StyleID, tg.Stylenumber AS Code, tg.Garment AS Desc1,
                       gl.Label AS Brand, sw.sizeway AS SizePGroupName, s.season AS Season,
                       gd.categoryDescription AS Department, gc.categoryDescription AS Class, s.season AS SubClass
                FROM ((((tblGarments AS tg
                     INNER JOIN tblGarmentLabels AS gl    ON gl.LabelId    = tg.LabelId)
                     INNER JOIN tblSizeways AS sw          ON sw.sizewayId  = tg.sizewayId1)
                     INNER JOIN tblSeason AS s             ON s.seasonId    = tg.seasonId)
                     INNER JOIN tblGarmentCategories AS gc ON gc.categoryId = tg.categoryId)
                     INNER JOIN tblGarmentCategories AS gd ON gd.categoryId = tg.DepartmentId
                {whereClause};";
            using var conn = _context.CreateERPConnection();
            return await conn.QueryAsync<tbl_Import_Styles>(query);
        }

        public async Task<int> InsertStyleIfNotExistsAsync(tbl_Import_Styles style)
        {
            const string sql = @"
                INSERT INTO tbl_Import_Styles
                    (PUID,Version,SystemFlag_Active,OwnerUID,
                     Code,Desc1,Desc2,Brand,Material,Cost,Markup,Retail,MSRP,WholesalePrice,
                     SupplierCode,SizePGroupName,Season,Department,Class,Subclass,
                     SizeSGroupName,ColorGroupName,SupplierName,Weight,Size2_Caption,WebProduct)
                SELECT 0,0,0,0,
                       @Code,@Desc1,@Desc2,@Brand,@Material,@Cost,@Markup,@Retail,@MSRP,@WholesalePrice,
                       @SupplierCode,@SizePGroupName,@Season,@Department,@Class,@Subclass,
                       @SizeSGroupName,@ColorGroupName,@SupplierName,@Weight,@Size2_Caption,@WebProduct
                WHERE NOT EXISTS (
                    SELECT 1 FROM tbl_Import_Styles
                    WHERE Code = @Code AND ISNULL(WebProduct,'') = ISNULL(@WebProduct,''));";
            using var conn = _context.CreateRMSConnection();
            return await conn.ExecuteAsync(sql, new
            {
                style.Code, style.Desc1, style.Desc2, style.Brand, style.Material,
                style.Cost, style.Markup, style.Retail, style.MSRP, style.WholesalePrice,
                style.SupplierCode, style.SizePGroupName, style.Season, style.Department, style.Class,
                Subclass       = style.Subclass,
                style.SizeSGroupName,
                ColorGroupName = "GarmentColours",
                style.SupplierName, style.Weight,
                Size2_Caption  = style.Size2_Caption,
                WebProduct     = style.WebProduct
            });
        }

        #endregion

        #region Style Product Variants

        public async Task TransferStyleItemsAsync(StyleTransferFilter filter)
        {
            var whereClause = GetTagWhereClause(filter);
            var query = $@"
                SELECT DISTINCT
                    0 AS uid, 0 AS PUID, 0 AS VERSION, 0 AS [SystemFlag_Active], 0 AS [OwnerUID],
                    tg.Stylenumber AS StyleCode, tg.garment AS Desc1,
                    '' AS [SizePGroupName], s.SizeLabel AS SizePCode,
                    '' AS [ColorGroupName], cl.colour AS ColorCode,
                    'Yeronga School' AS [SupplierCode], '' AS [SupplierName],
                    gd.categoryDescription AS Department,
                    tgc.tOTALcOST1 AS COST, TGC.wHOLESALEpRICE1 AS RETAIL,
                    gs.Barcode AS UPC, gs.Barcode AS PLU,
                    '' AS [SizeSGroupName], '' AS SIIZESCODE, gl.Label AS BRAND,
                    gc.categoryDescription AS [Class], 'Default' AS [SubClass],
                    tblSeason.season AS SeasonCode, TGC.wHOLESALEpRICE1 AS MSRP,
                    0 AS MARKUP, 0 AS QTY1, '' AS DESC2, 0 AS WEIGHT
                FROM (((((((
                    tblGarmentSizes AS gs
                    INNER JOIN tblGarments AS tg         ON tg.StyleID     = gs.styleId)
                    INNER JOIN tblColours cl              ON cl.colourId    = gs.colourwayid)
                    INNER JOIN tblSizes AS s              ON s.SizeId       = gs.sizeID)
                    INNER JOIN tblGarmentCategories AS gd ON gd.CategoryId  = tg.DepartmentId)
                    INNER JOIN tblGarmentLabels gl        ON gl.LabelId     = tg.LabelId)
                    INNER JOIN tblSeason                  ON tblSeason.SeasonID = tg.SeasonID)
                    INNER JOIN tblGarmentCategories AS gc ON gc.CategoryId  = tg.CategoryId)
                    INNER JOIN TBLGARMENTCOLOURS AS TGC   ON TGC.STYLEID    = TG.STYLEID
                {whereClause};";

            using var readConn = _context.CreateERPConnection();
            var items = (await readConn.QueryAsync<tbl_Import_Products>(query)).ToList();
            if (!items.Any()) return;

            foreach (var item in items)
            {
                item.StyleCode      = item.StyleCode?.Trim().ToLower();
                item.ColorGroupName = "GarmentColours";
            }
            await InsertStyleItemsAsync(items);
        }

        public async Task InsertStyleItemsAsync(IEnumerable<tbl_Import_Products> items)
        {
            const string sql = @"
                INSERT INTO tbl_Import_Products
                    (PUID,Version,SystemFlag_Active,OwnerUID,
                     StyleCode,Desc1,SizePGroupName,SizePCode,ColorGroupName,ColorCode,
                     SupplierCode,SupplierName,Department,Cost,Retail,UPC,PLU,
                     SizeSGroupName,SizeSCode,Brand,Class,SubClass,
                     SeasonCode,MSRP,Markup,Qty,Desc2,Weight)
                SELECT @PUID,@Version,@SystemFlag_Active,@OwnerUID,
                       @StyleCode,@Desc1,@SizePGroupName,@SizePCode,@ColorGroupName,@ColorCode,
                       @SupplierCode,@SupplierName,@Department,@Cost,@Retail,@UPC,@PLU,
                       @SizeSGroupName,@SizeSCode,@Brand,@Class,@SubClass,
                       @SeasonCode,@MSRP,@Markup,@Qty,@Desc2,@Weight
                WHERE NOT EXISTS (
                    SELECT 1 FROM tbl_Import_Products
                    WHERE StyleCode = @StyleCode AND SizePCode = @SizePCode
                      AND ColorCode = @ColorCode AND ISNULL(UPC,'') = ISNULL(@UPC,''));";
            using var conn = _context.CreateRMSConnection();
            foreach (var item in items)
                await conn.ExecuteAsync(sql, item);
        }

        #endregion

        #region Styles Dropdown

        public async Task<IEnumerable<StyleItem>> GetStyleItemsForDropdownAsync()
        {
            const string query = @"
                SELECT tg.StyleID, tg.Stylenumber AS Code, tg.Garment AS Desc1,
                       gl.Label AS Brand, s.season AS Season
                FROM (((tblGarments AS tg
                     INNER JOIN tblGarmentLabels AS gl ON gl.LabelId  = tg.LabelId)
                     INNER JOIN tblSeason AS s          ON s.seasonId  = tg.seasonId)
                     INNER JOIN tblGarmentCategories AS gc ON gc.categoryId = tg.categoryId)
                ORDER BY tg.Stylenumber;";
            using var conn = _context.CreateERPConnection();
            return await conn.QueryAsync<StyleItem>(query);
        }

        #endregion
    }
}
