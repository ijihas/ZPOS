using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5BackfillFinancialYearsAndVoucherSeries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Companies created before the merge: a current financial year (from the company's financial-year start
            // month), then the default voucher series for every branch in it (same as VoucherSeriesDefaults).
            migrationBuilder.Sql("""
                INSERT INTO tenancy.financial_years ("Id", "TenantId", "Name", "StartDate", "EndDate", "IsActive", "IsDefault", "IsClosed", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), c."Id",
                       CASE WHEN extract(year FROM y.start_date) = extract(year FROM y.start_date + interval '1 year' - interval '1 day')
                            THEN extract(year FROM y.start_date)::text
                            ELSE extract(year FROM y.start_date)::text || '-' || extract(year FROM y.start_date + interval '1 year' - interval '1 day')::text END,
                       y.start_date, (y.start_date + interval '1 year' - interval '1 day')::date, TRUE, TRUE, FALSE, now(), FALSE
                FROM tenancy.companies c
                LEFT JOIN tenancy.company_settings s ON s."TenantId" = c."Id"
                CROSS JOIN LATERAL (
                    SELECT make_date(
                        CASE WHEN extract(month FROM now())::int >= coalesce(s."FinancialYearStartMonth", 1)
                             THEN extract(year FROM now())::int ELSE extract(year FROM now())::int - 1 END,
                        coalesce(s."FinancialYearStartMonth", 1), 1) AS start_date) y
                WHERE TRUE
                  AND NOT EXISTS (SELECT 1 FROM tenancy.financial_years f WHERE f."TenantId" = c."Id" AND NOT f."IsDeleted");

                INSERT INTO tenancy.voucher_series ("Id", "TenantId", "BranchId", "FinancialYearId", "VoucherType", "SeriesName", "Prefix",
                                                    "StartingNumber", "CurrentNumber", "NumberLength", "IsDefault", "AutoGenerateNumber", "IsActive", "CreatedAt", "IsDeleted")
                SELECT gen_random_uuid(), b."TenantId", b."Id", f."Id", t.type, 'Default', t.prefix, 1, 0, 7, TRUE, TRUE, TRUE, now(), FALSE
                FROM tenancy.branches b
                JOIN tenancy.financial_years f ON f."TenantId" = b."TenantId" AND f."IsDefault" AND NOT f."IsDeleted"
                CROSS JOIN (VALUES ('SalesInvoice','SI'),('PurchaseInvoice','PI'),('SalesReturn','SR'),('PurchaseReturn','PR'),('ReceiptVoucher','RV'),
                                   ('PaymentVoucher','PV'),('JournalVoucher','JV'),('StockTransfer','ST'),('StockAdjustment','SA'),('DeliveryNote','DN'),
                                   ('PurchaseOrder','PO'),('PurchaseOrderReturn','POR'),('DeliveryNoteReceipt','GRN'),('DeliveryNoteReceiptReturn','GRR'),
                                   ('Contra','CON'),('DebitNote','DBN'),('CreditNote','CRN')) AS t(type, prefix)
                WHERE NOT b."IsDeleted"
                  AND NOT EXISTS (SELECT 1 FROM tenancy.voucher_series v
                                  WHERE v."BranchId" = b."Id" AND v."FinancialYearId" = f."Id" AND v."VoucherType" = t.type AND NOT v."IsDeleted");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
