using accounting_software.Data;
using accounting_software.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Services.Rules;

/// <summary>
/// Maps a semantic <see cref="AccountRole"/> to a concrete account in the Chart
/// of Accounts (by code). Keeping this mapping in one place means posting rules
/// never hard-code account ids, and re-mapping a role (e.g. pointing Bank at a
/// different account) is a single-line change.
/// </summary>
public class AccountResolver
{
    private readonly AppDbContext _db;
    public AccountResolver(AppDbContext db) => _db = db;

    // Role -> account code. These codes match the seeded Chart of Accounts.
    private static readonly IReadOnlyDictionary<AccountRole, string> RoleToCode =
        new Dictionary<AccountRole, string>
        {
            [AccountRole.Cash] = "1010",
            [AccountRole.Bank] = "1020",
            [AccountRole.AccountsReceivable] = "1100",
            [AccountRole.Inventory] = "1200",
            [AccountRole.FixedAsset] = "1500",
            [AccountRole.AccountsPayable] = "2010",
            [AccountRole.SalesTaxPayable] = "2200",
            [AccountRole.SalaryPayable] = "2010", // demo: reuse AP-style liability
            [AccountRole.SalesRevenue] = "4010",
            [AccountRole.CostOfGoodsSold] = "5010",
            [AccountRole.SalaryExpense] = "5100",
            [AccountRole.DepreciationExpense] = "5500",
            [AccountRole.AccumulatedDepreciation] = "1500", // contra-asset (demo)
            [AccountRole.InventoryGainLoss] = "5010"
        };

    public async Task<Account> ResolveAsync(AccountRole role)
    {
        if (!RoleToCode.TryGetValue(role, out var code))
            throw new InvalidOperationException($"No account is mapped for role '{role}'.");

        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Code == code)
            ?? throw new InvalidOperationException(
                $"Account with code '{code}' (role '{role}') was not found in the Chart of Accounts.");

        return account;
    }
}
