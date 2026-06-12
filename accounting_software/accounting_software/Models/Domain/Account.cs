using System.ComponentModel.DataAnnotations;

namespace accounting_software.Models.Domain;

/// <summary>
/// A single line in the Chart of Accounts. Accounts form a self-referencing
/// tree (an account can be a header/parent that groups child accounts), which
/// is how real ERPs model account groups and sub-ledgers.
/// </summary>
public class Account
{
    public int Id { get; set; }

    /// <summary>Numeric/string code, e.g. "1000" Cash, "4000" Sales Revenue.</summary>
    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? Description { get; set; }

    public AccountType Type { get; set; }

    public NormalBalance NormalBalance { get; set; }

    /// <summary>Header accounts (groups) cannot be posted to directly.</summary>
    public bool IsHeader { get; set; }

    public bool IsActive { get; set; } = true;

    // Self-referencing hierarchy for account groups.
    public int? ParentAccountId { get; set; }
    public Account? ParentAccount { get; set; }
    public ICollection<Account> Children { get; set; } = new List<Account>();

    public ICollection<JournalLine> JournalLines { get; set; } = new List<JournalLine>();
}
