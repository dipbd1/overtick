using System.Text.Json;
using System.Text.Json.Serialization;

namespace Overtick.Core;

public sealed class BackupEntry
{
    public required string TweakId { get; init; }
    public Dictionary<string, object?> Data { get; init; } = new();
}

public sealed class SessionBackup
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string SessionId { get; init; } = Guid.NewGuid().ToString("N");
    public List<BackupEntry> Entries { get; init; } = new();
    public List<string> AppliedTweakIds { get; init; } = new();
}

public sealed class BackupManager
{
    public static string BackupDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Overtick", "backups");

    public static string LegacyBackupDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "GamerBoost", "backups");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string CreateSessionBackup()
    {
        Directory.CreateDirectory(BackupDirectory);
        var session = new SessionBackup();
        var path = GetSessionPath(session.SessionId);
        SaveSession(session, path);
        return path;
    }

    public void AddEntry(string sessionPath, BackupEntry entry)
    {
        var session = LoadSession(sessionPath);
        session.Entries.Add(entry);
        if (!session.AppliedTweakIds.Contains(entry.TweakId))
            session.AppliedTweakIds.Add(entry.TweakId);
        SaveSession(session, sessionPath);
    }

    public SessionBackup LoadSession(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<SessionBackup>(json, JsonOptions)
            ?? throw new InvalidOperationException("Invalid backup file.");
    }

    public void SaveSession(SessionBackup session, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(session, JsonOptions);
        File.WriteAllText(path, json);
    }

    public IReadOnlyList<string> ListBackups()
    {
        var files = ListBackupsInDirectory(BackupDirectory);
        if (files.Count == 0)
            files = ListBackupsInDirectory(LegacyBackupDirectory);
        return files;
    }

    private static IReadOnlyList<string> ListBackupsInDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            return Array.Empty<string>();
        return Directory.GetFiles(directory, "*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToList();
    }

    public static string GetSessionPath(string sessionId) =>
        Path.Combine(BackupDirectory, $"{sessionId}.json");
}
