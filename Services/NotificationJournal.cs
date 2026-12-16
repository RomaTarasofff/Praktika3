using System.Text.Json;
using System.Text.Json.Serialization;
using Praktika3.Models;

namespace Praktika3.Services;

public sealed class NotificationJournal : IDisposable
{
    private static readonly JsonSerializerOptions Serialization = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string path;
    private readonly SemaphoreSlim gate = new(1, 1);

    public NotificationJournal(IConfiguration configuration, IWebHostEnvironment environment)
    {
        path = Path.GetFullPath(configuration["NotificationLog:Path"] ?? "App_Data/notifications.jsonl",
            environment.ContentRootPath);
    }

    public async Task AppendAsync(JournalEntry entry)
    {
        await gate.WaitAsync();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.AppendAllTextAsync(path, JsonSerializer.Serialize(entry, Serialization) + Environment.NewLine);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<JournalEntry>> RecentAsync(CancellationToken cancellationToken)
    {
        const int maxRows = 100;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var entries = new Queue<JournalEntry>(maxRows);
            if (!File.Exists(path))
                return [];

            await foreach (var line in File.ReadLinesAsync(path, cancellationToken))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var entry = JsonSerializer.Deserialize<JournalEntry>(line, Serialization)
                    ?? throw new JsonException("Invalid notification journal row.");
                if (entries.Count == maxRows)
                    entries.Dequeue();
                entries.Enqueue(entry);
            }
            return entries.Reverse().ToArray();
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
