using accounting_software.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Data;

/// <summary>
/// Applies migrations and seeds a realistic Chart of Accounts plus a few months
/// of balanced double-entry journals. Idempotent: only seeds an empty database.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.MigrateAsync();

        // Customers are seeded independently so they backfill on databases that
        // were created before the Sales module was added.
        await SeedCustomersAsync(db);

        if (await db.Accounts.AnyAsync())
            return;

        // --- Header (group) accounts: one per accounting element ----------------
        var assets = Header("1000", "Assets", AccountType.Asset, NormalBalance.Debit);
        var liabilities = Header("2000", "Liabilities", AccountType.Liability, NormalBalance.Credit);
        var equity = Header("3000", "Equity", AccountType.Equity, NormalBalance.Credit);
        var revenue = Header("4000", "Revenue", AccountType.Revenue, NormalBalance.Credit);
        var expenses = Header("5000", "Expenses", AccountType.Expense, NormalBalance.Debit);
        db.Accounts.AddRange(assets, liabilities, equity, revenue, expenses);
        await db.SaveChangesAsync();

        // --- Postable accounts -------------------------------------------------
        var cash = Post("1010", "Cash on Hand", AccountType.Asset, NormalBalance.Debit, assets,
            "Physical currency and petty cash held by the business.");
        var bank = Post("1020", "Bank — Operating Account", AccountType.Asset, NormalBalance.Debit, assets,
            "Primary checking account used for day-to-day operations.");
        var ar = Post("1100", "Accounts Receivable", AccountType.Asset, NormalBalance.Debit, assets,
            "Money owed to you by customers for credit sales.");
        var inventory = Post("1200", "Inventory", AccountType.Asset, NormalBalance.Debit, assets,
            "Goods held for sale, valued at cost.");
        var equipment = Post("1500", "Equipment", AccountType.Asset, NormalBalance.Debit, assets,
            "Long-lived productive assets, net of accumulated depreciation.");

        var ap = Post("2010", "Accounts Payable", AccountType.Liability, NormalBalance.Credit, liabilities,
            "Money you owe suppliers for purchases on credit.");
        var taxPayable = Post("2200", "Sales Tax Payable", AccountType.Liability, NormalBalance.Credit, liabilities,
            "Tax collected from customers and owed to the tax authority.");
        var loan = Post("2500", "Bank Loan", AccountType.Liability, NormalBalance.Credit, liabilities,
            "Outstanding principal on borrowed funds.");

        var capital = Post("3010", "Share Capital", AccountType.Equity, NormalBalance.Credit, equity,
            "Owners' invested capital.");
        var retained = Post("3900", "Retained Earnings", AccountType.Equity, NormalBalance.Credit, equity,
            "Accumulated profits retained in the business.");

        var sales = Post("4010", "Sales Revenue", AccountType.Revenue, NormalBalance.Credit, revenue,
            "Income earned from selling goods or services.");
        var serviceRev = Post("4020", "Service Revenue", AccountType.Revenue, NormalBalance.Credit, revenue,
            "Income earned from providing services.");

        var cogs = Post("5010", "Cost of Goods Sold", AccountType.Expense, NormalBalance.Debit, expenses,
            "Direct cost of the inventory that was sold.");
        var salaries = Post("5100", "Salaries & Wages", AccountType.Expense, NormalBalance.Debit, expenses,
            "Employee compensation expense.");
        var rent = Post("5200", "Rent Expense", AccountType.Expense, NormalBalance.Debit, expenses,
            "Cost of leased premises.");
        var utilities = Post("5300", "Utilities", AccountType.Expense, NormalBalance.Debit, expenses,
            "Electricity, water, internet and similar costs.");
        var marketing = Post("5400", "Marketing & Advertising", AccountType.Expense, NormalBalance.Debit, expenses,
            "Costs to promote the business.");
        var depreciation = Post("5500", "Depreciation Expense", AccountType.Expense, NormalBalance.Debit, expenses,
            "Allocation of asset cost over its useful life.");

        db.Accounts.AddRange(cash, bank, ar, inventory, equipment, ap, taxPayable, loan,
            capital, retained, sales, serviceRev, cogs, salaries, rent, utilities, marketing, depreciation);
        await db.SaveChangesAsync();

        // --- Opening balances & a few months of activity -----------------------
        var entries = new List<JournalEntry>();
        int seq = 1;

        // Opening capital injection: Dr Bank / Cr Share Capital
        entries.Add(Entry(ref seq, new DateTime(2026, 1, 1), "Initial capital injection by shareholders",
            (bank, 250_000m, 0), (capital, 0, 250_000m)));

        // Bank loan drawn down: Dr Bank / Cr Loan
        entries.Add(Entry(ref seq, new DateTime(2026, 1, 3), "Bank loan disbursement",
            (bank, 100_000m, 0), (loan, 0, 100_000m)));

        // Purchase equipment: Dr Equipment / Cr Bank
        entries.Add(Entry(ref seq, new DateTime(2026, 1, 5), "Purchase of office & production equipment",
            (equipment, 80_000m, 0), (bank, 0, 80_000m)));

        // Buy inventory on credit: Dr Inventory / Cr AP
        entries.Add(Entry(ref seq, new DateTime(2026, 1, 8), "Inventory purchased on account from supplier",
            (inventory, 60_000m, 0), (ap, 0, 60_000m)));

        // Monthly recurring activity across Jan–May.
        var monthly = new[]
        {
            new DateTime(2026,1,31), new DateTime(2026,2,28), new DateTime(2026,3,31),
            new DateTime(2026,4,30), new DateTime(2026,5,31)
        };
        decimal[] revenueByMonth = { 90_000m, 120_000m, 150_000m, 180_000m, 210_000m };

        for (int i = 0; i < monthly.Length; i++)
        {
            var d = monthly[i];
            var rev = revenueByMonth[i];

            // Credit sale: Dr AR / Cr Sales + Cr Sales Tax (10%)
            var tax = Math.Round(rev * 0.10m, 2);
            entries.Add(Entry(ref seq, d, $"Monthly credit sales — {d:MMM yyyy}",
                (ar, rev + tax, 0), (sales, 0, rev), (taxPayable, 0, tax)));

            // Cost of goods sold ~55% of revenue: Dr COGS / Cr Inventory
            var cost = Math.Round(rev * 0.55m, 2);
            entries.Add(Entry(ref seq, d, $"Cost of goods sold — {d:MMM yyyy}",
                (cogs, cost, 0), (inventory, 0, cost)));

            // Collect 80% of receivables: Dr Bank / Cr AR
            var collected = Math.Round((rev + tax) * 0.80m, 2);
            entries.Add(Entry(ref seq, d, $"Customer collections — {d:MMM yyyy}",
                (bank, collected, 0), (ar, 0, collected)));

            // Operating expenses paid from bank.
            entries.Add(Entry(ref seq, d, $"Payroll — {d:MMM yyyy}",
                (salaries, 22_000m, 0), (bank, 0, 22_000m)));
            entries.Add(Entry(ref seq, d, $"Office rent — {d:MMM yyyy}",
                (rent, 6_500m, 0), (bank, 0, 6_500m)));
            entries.Add(Entry(ref seq, d, $"Utilities — {d:MMM yyyy}",
                (utilities, 2_200m, 0), (bank, 0, 2_200m)));
            entries.Add(Entry(ref seq, d, $"Marketing campaigns — {d:MMM yyyy}",
                (marketing, 8_000m + i * 1_500m, 0), (bank, 0, 8_000m + i * 1_500m)));
            entries.Add(Entry(ref seq, d, $"Depreciation — {d:MMM yyyy}",
                (depreciation, 1_333m, 0), (equipment, 0, 1_333m)));

            // Pay down supplier balance.
            entries.Add(Entry(ref seq, d, $"Supplier payment — {d:MMM yyyy}",
                (ap, 9_000m, 0), (bank, 0, 9_000m)));
        }

        db.JournalEntries.AddRange(entries);
        await db.SaveChangesAsync();
    }

    /// <summary>Seeds customers for the Sales / Auto-Journal module (idempotent).</summary>
    private static async Task SeedCustomersAsync(AppDbContext db)
    {
        if (await db.Customers.AnyAsync())
            return;

        db.Customers.AddRange(
            new Customer { Name = "Acme Industries Ltd", Email = "ap@acme.example", PaymentTermsDays = 30 },
            new Customer { Name = "Globex Corporation", Email = "billing@globex.example", PaymentTermsDays = 45 },
            new Customer { Name = "Initech LLC", Email = "accounts@initech.example", PaymentTermsDays = 15 },
            new Customer { Name = "Umbrella Retail Group", Email = "finance@umbrella.example", PaymentTermsDays = 60 }
        );
        await db.SaveChangesAsync();
    }

    private static Account Header(string code, string name, AccountType type, NormalBalance nb) => new()
    {
        Code = code,
        Name = name,
        Type = type,
        NormalBalance = nb,
        IsHeader = true,
        IsActive = true,
        Description = $"Top-level group for all {type.ToString().ToLower()} accounts."
    };

    private static Account Post(string code, string name, AccountType type, NormalBalance nb,
        Account parent, string description) => new()
    {
        Code = code,
        Name = name,
        Type = type,
        NormalBalance = nb,
        IsHeader = false,
        IsActive = true,
        ParentAccountId = parent.Id,
        Description = description
    };

    private static JournalEntry Entry(ref int seq, DateTime date, string memo,
        params (Account account, decimal debit, decimal credit)[] lines)
    {
        var je = new JournalEntry
        {
            Reference = $"JE-2026-{seq:D4}",
            Date = date,
            Memo = memo,
            Status = JournalStatus.Posted,
            CreatedBy = "system.seed",
            CreatedAtUtc = DateTime.UtcNow,
            Lines = lines.Select(l => new JournalLine
            {
                AccountId = l.account.Id,
                Debit = l.debit,
                Credit = l.credit,
                Description = memo
            }).ToList()
        };
        seq++;
        return je;
    }
}
