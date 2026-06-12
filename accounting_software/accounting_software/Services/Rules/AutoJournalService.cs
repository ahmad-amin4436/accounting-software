using accounting_software.Data;
using accounting_software.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Services.Rules;

/// <summary>
/// The accounting rules engine. Takes a <see cref="PostingRequest"/> describing a
/// business event, enforces the double-entry invariant (debits == credits), and
/// generates a balanced, posted <see cref="JournalEntry"/> in the general ledger.
/// This is what makes "post a sales invoice" automatically create the correct
/// Dr/Cr entry without the user knowing any accounting.
/// </summary>
public class AutoJournalService
{
    private readonly AppDbContext _db;
    private readonly AccountResolver _resolver;
    private readonly ILogger<AutoJournalService> _logger;

    public AutoJournalService(AppDbContext db, AccountResolver resolver, ILogger<AutoJournalService> logger)
    {
        _db = db;
        _resolver = resolver;
        _logger = logger;
    }

    /// <summary>
    /// Validates and posts the request as a balanced journal entry.
    /// Throws <see cref="UnbalancedEntryException"/> if debits != credits.
    /// </summary>
    public async Task<JournalEntry> PostAsync(PostingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // --- Double-entry guard: the heart of the rules engine ----------------
        if (!request.IsBalanced)
        {
            _logger.LogWarning(
                "Rejected unbalanced posting for {Source} {Ref}: Dr {Dr} != Cr {Cr}",
                request.SourceType, request.SourceReference, request.TotalDebit, request.TotalCredit);
            throw new UnbalancedEntryException(request.TotalDebit, request.TotalCredit);
        }

        var entry = new JournalEntry
        {
            Reference = await NextReferenceAsync(request.Date),
            Date = request.Date,
            Memo = request.Memo,
            Status = JournalStatus.Posted,
            CreatedBy = request.CreatedBy,
            CreatedAtUtc = DateTime.UtcNow,
            Lines = new List<JournalLine>()
        };

        foreach (var line in request.Lines)
        {
            var account = await _resolver.ResolveAsync(line.Role);
            entry.Lines.Add(new JournalLine
            {
                AccountId = account.Id,
                Debit = line.Debit,
                Credit = line.Credit,
                Description = line.Description
            });
        }

        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Auto-posted {Ref} from {Source} {SourceRef} for {Amount:C}",
            entry.Reference, request.SourceType, request.SourceReference, request.TotalDebit);

        return entry;
    }

    /// <summary>Generates the next sequential journal reference for the year.</summary>
    private async Task<string> NextReferenceAsync(DateTime date)
    {
        var year = date.Year;
        var prefix = $"JE-{year}-";
        var lastNum = await _db.JournalEntries
            .Where(j => j.Reference.StartsWith(prefix))
            .Select(j => j.Reference)
            .ToListAsync();

        var max = lastNum
            .Select(r => int.TryParse(r[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}{max + 1:D4}";
    }
}

/// <summary>Thrown when a posting request's debits do not equal its credits.</summary>
public sealed class UnbalancedEntryException : Exception
{
    public UnbalancedEntryException(decimal debit, decimal credit)
        : base($"Journal entry is not balanced: debits {debit:C} do not equal credits {credit:C}.") { }
}
