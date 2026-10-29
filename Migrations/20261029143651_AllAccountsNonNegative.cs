using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Migrations
{
    /// <inheritdoc />
    public partial class AllAccountsNonNegative : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_accounts_user_balance_nonnegative",
                table: "accounts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_accounts_balance_nonnegative",
                table: "accounts",
                sql: "balance >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_accounts_balance_nonnegative",
                table: "accounts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_accounts_user_balance_nonnegative",
                table: "accounts",
                sql: "\"type\" <> 'User' OR balance >= 0");
        }
    }
}
