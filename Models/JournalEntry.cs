namespace Praktika3.Models;

public sealed record JournalEntry(
    DateTimeOffset SentAt,
    Channel Channel,
    string Recipient,
    bool Success,
    string Result);

public sealed record JournalPage(IReadOnlyList<JournalEntry> Entries, bool ReadFailed);
