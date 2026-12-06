using Microsoft.EntityFrameworkCore.Migrations;
using Wallet.Services;

#nullable disable

namespace Wallet.Migrations
{
    /// <inheritdoc />
    public partial class IncreaseSystemFloatStartingBalance : Migration
    {
        private const long PreviousSystemFloatStartingBalanceKobo = 100_000_000_000L;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $"""
                UPDATE accounts
                SET balance = {WalletLimits.SystemFloatStartingBalanceKobo}
                WHERE account_number = '0000000000'
                  AND balance = {PreviousSystemFloatStartingBalanceKobo};
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                $"""
                UPDATE accounts
                SET balance = {PreviousSystemFloatStartingBalanceKobo}
                WHERE account_number = '0000000000'
                  AND balance = {WalletLimits.SystemFloatStartingBalanceKobo};
                """);
        }
    }
}
