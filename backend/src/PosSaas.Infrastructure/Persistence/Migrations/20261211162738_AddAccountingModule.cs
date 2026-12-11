using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PosSaas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "accounting");

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerAccountId",
                schema: "taxes",
                table: "tax_calculation_rows",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "account_groups",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ParentGroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    Classification = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AllowsPosting = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsSystemRequired = table.Column<bool>(type: "boolean", nullable: false),
                    CodePrefix = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    NextLedgerNumber = table.Column<long>(type: "bigint", nullable: false),
                    LedgerNumberStep = table.Column<long>(type: "bigint", nullable: false),
                    LedgerNumberWidth = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_groups", x => x.Id);
                    table.CheckConstraint("CK_account_groups_numbering", "\"LedgerNumberStep\" > 0 AND \"LedgerNumberWidth\" BETWEEN 1 AND 12 AND \"NextLedgerNumber\" >= 0");
                    table.ForeignKey(
                        name: "FK_account_groups_account_groups_ParentGroupId",
                        column: x => x.ParentGroupId,
                        principalSchema: "accounting",
                        principalTable: "account_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_account_groups_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "journal_entries",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    FinancialYearId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SourceModule = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SourceReference = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReversalOfEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_journal_entries_branches_BranchId",
                        column: x => x.BranchId,
                        principalSchema: "tenancy",
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_entries_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_journal_entries_financial_years_FinancialYearId",
                        column: x => x.FinancialYearId,
                        principalSchema: "tenancy",
                        principalTable: "financial_years",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_entries_journal_entries_ReversalOfEntryId",
                        column: x => x.ReversalOfEntryId,
                        principalSchema: "accounting",
                        principalTable: "journal_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ledger_accounts",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsSystemRequired = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_accounts", x => x.Id);
                    table.UniqueConstraint("AK_ledger_accounts_Id_TenantId", x => new { x.Id, x.TenantId });
                    table.ForeignKey(
                        name: "FK_ledger_accounts_account_groups_AccountGroupId",
                        column: x => x.AccountGroupId,
                        principalSchema: "accounting",
                        principalTable: "account_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledger_accounts_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "journal_lines",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Debit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_lines", x => x.Id);
                    table.CheckConstraint("CK_journal_lines_one_sided_amount", "\"Debit\" >= 0 AND \"Credit\" >= 0 AND ((\"Debit\" = 0 AND \"Credit\" > 0) OR (\"Credit\" = 0 AND \"Debit\" > 0))");
                    table.ForeignKey(
                        name: "FK_journal_lines_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_journal_lines_journal_entries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "journal_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_lines_ledger_accounts_LedgerAccountId",
                        column: x => x.LedgerAccountId,
                        principalSchema: "accounting",
                        principalTable: "ledger_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ledger_account_audits",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_account_audits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ledger_account_audits_companies_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_account_audits_ledger_accounts_LedgerAccountId",
                        column: x => x.LedgerAccountId,
                        principalSchema: "accounting",
                        principalTable: "ledger_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tax_calculation_rows_LedgerAccountId_TenantId",
                schema: "taxes",
                table: "tax_calculation_rows",
                columns: new[] { "LedgerAccountId", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_company_code",
                schema: "accounting",
                table: "account_groups",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_ParentGroupId",
                schema: "accounting",
                table: "account_groups",
                column: "ParentGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_account_groups_TenantId",
                schema: "accounting",
                table: "account_groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_BranchId",
                schema: "accounting",
                table: "journal_entries",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_date_status",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "EntryDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_FinancialYearId",
                schema: "accounting",
                table: "journal_entries",
                column: "FinancialYearId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_one_reversal",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "ReversalOfEntryId" },
                unique: true,
                filter: "\"ReversalOfEntryId\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_ReversalOfEntryId",
                schema: "accounting",
                table: "journal_entries",
                column: "ReversalOfEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_TenantId",
                schema: "accounting",
                table: "journal_entries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_entries_voucher_number",
                schema: "accounting",
                table: "journal_entries",
                columns: new[] { "TenantId", "BranchId", "FinancialYearId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_entry_order",
                schema: "accounting",
                table: "journal_lines",
                columns: new[] { "TenantId", "JournalEntryId", "LineNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_JournalEntryId",
                schema: "accounting",
                table: "journal_lines",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_ledger",
                schema: "accounting",
                table: "journal_lines",
                columns: new[] { "TenantId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_LedgerAccountId",
                schema: "accounting",
                table: "journal_lines",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_lines_TenantId",
                schema: "accounting",
                table: "journal_lines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_history",
                schema: "accounting",
                table: "ledger_account_audits",
                columns: new[] { "TenantId", "LedgerAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_LedgerAccountId",
                schema: "accounting",
                table: "ledger_account_audits",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_account_audits_TenantId",
                schema: "accounting",
                table: "ledger_account_audits",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_AccountGroupId",
                schema: "accounting",
                table: "ledger_accounts",
                column: "AccountGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_company_code",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_company_name",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_group_status",
                schema: "accounting",
                table: "ledger_accounts",
                columns: new[] { "TenantId", "AccountGroupId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_accounts_TenantId",
                schema: "accounting",
                table: "ledger_accounts",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_tax_calculation_rows_ledger_accounts_LedgerAccountId_Tenant~",
                schema: "taxes",
                table: "tax_calculation_rows",
                columns: new[] { "LedgerAccountId", "TenantId" },
                principalSchema: "accounting",
                principalTable: "ledger_accounts",
                principalColumns: new[] { "Id", "TenantId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tax_calculation_rows_ledger_accounts_LedgerAccountId_Tenant~",
                schema: "taxes",
                table: "tax_calculation_rows");

            migrationBuilder.DropTable(
                name: "journal_lines",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "ledger_account_audits",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "journal_entries",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "ledger_accounts",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "account_groups",
                schema: "accounting");

            migrationBuilder.DropIndex(
                name: "IX_tax_calculation_rows_LedgerAccountId_TenantId",
                schema: "taxes",
                table: "tax_calculation_rows");

            migrationBuilder.DropColumn(
                name: "LedgerAccountId",
                schema: "taxes",
                table: "tax_calculation_rows");
        }
    }
}
