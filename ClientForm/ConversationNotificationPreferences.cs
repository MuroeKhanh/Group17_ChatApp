using System.Text.Json;

namespace ClientForm;

/// <summary>Lưu lựa chọn tắt thông báo theo tài khoản trên máy hiện tại.</summary>
internal sealed class ConversationNotificationPreferences
{
    private readonly string filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Zalu", "notification-preferences.json");
    private Dictionary<string, HashSet<string>> muted = new(StringComparer.OrdinalIgnoreCase);

    public ConversationNotificationPreferences()
    {
        try
        {
            if (!File.Exists(filePath)) return;
            var saved = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(filePath));
            if (saved == null) return;
            foreach (var entry in saved)
                muted[entry.Key] = new HashSet<string>(entry.Value, StringComparer.OrdinalIgnoreCase);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
    }

    public bool IsMuted(string? username, string roomId) =>
        username != null && muted.TryGetValue(username, out var rooms) && rooms.Contains(roomId);

    public void SetMuted(string username, string roomId, bool value)
    {
        var updated = muted.ToDictionary(x => x.Key,
            x => new HashSet<string>(x.Value, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        if (!updated.TryGetValue(username, out var rooms))
            updated[username] = rooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (value) rooms.Add(roomId);
        else rooms.Remove(roomId);

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var data = updated.ToDictionary(x => x.Key, x => x.Value.ToArray());
        string temporary = filePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(data));
        File.Move(temporary, filePath, overwrite: true);
        muted = updated;
    }
}
