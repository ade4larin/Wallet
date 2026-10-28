using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Migrations
{
    /// <inheritdoc />
    public partial class RemovedLedgerDeleteOnCascade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ledger_entries_accounts_account_id",
                table: "ledger_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_entries_transactions_transaction_id",
                table: "ledger_entries");

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_entries_accounts_account_id",
                table: "ledger_entries",
                column: "account_id",
                principalTable: "accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_entries_transactions_transaction_id",
                table: "ledger_entries",
                column: "transaction_id",
                principalTable: "transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ledger_entries_accounts_account_id",
                table: "ledger_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_entries_transactions_transaction_id",
                table: "ledger_entries");

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_entries_accounts_account_id",
                table: "ledger_entries",
                column: "account_id",
                principalTable: "accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_entries_transactions_transaction_id",
                table: "ledger_entries",
                column: "transaction_id",
                principalTable: "transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
