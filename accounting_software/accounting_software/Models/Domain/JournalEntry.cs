using System.ComponentModel.DataAnnotations;

namespace accounting_software.Models.Domain;

/// <summary>
/// A double-entry journal entry (a "voucher"). The sum of debit lines must
/// equal the sum of credit lines — this is the invariant that keeps the books
/// balanced and the accounting equation intact.
/// </summary>
public class JournalEntry
{
    public int Id { get; set; }

    /// <summary>Human-readable reference, e.g. "JE-2026-0042".</summary>
    [Required, MaxLength(30)]
    public string Reference { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    [Required, MaxLength(250)]
    public string Memo { get; set; } = string.Empty;

    public JournalStatus Status { get; set; } = JournalStatus.Draft;

    [MaxLength(80)]
    public string? CreatedBy { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<JournalLine> Lines { get; set; } = new List<JournalLine>();

    // Convenience totals (not mapped as computed columns to keep the demo simple).
    public decimal TotalDebit => Lines.Sum(l => l.Debit);
    public decimal TotalCredit => Lines.Sum(l => l.Credit);
    public bool IsBalanced => TotalDebit == TotalCredit && TotalDebit > 0;
}

/// <summary>One leg of a journal entry: a single account debited or credited.</summary>
public class JournalLine
{
    public int Id { get; set; }

    public int JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;

    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;

    [MaxLength(250)]
    public string? Description { get; set; }

    /// <summary>Exactly one of Debit / Credit should be non-zero per line.</summary>
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}
