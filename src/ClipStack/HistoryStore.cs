using System.Text.Json;

namespace ClipStack;

/// <summary>The clipboard history, newest first. Pinned items are kept beyond the limit.</summary>
public sealed class HistoryStore
{
    /// <summary>Copies larger than this are not recorded (keeps the history file and UI fast).</summary>
    public const int MaxTextLength = 1_000_000;

    private readonly AppSettings _settings;
    private readonly List<ClipItem> _items = new();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public HistoryStore(AppSettings settings) => _settings = settings;

    public IReadOnlyList<ClipItem> Items => _items;

    /// <summary>Raised on the UI thread whenever the list changes.</summary>
    public event Action? Changed;

    public void Load()
    {
        if (!_settings.SaveHistory || !File.Exists(AppPaths.HistoryFile))
            return;
        try
        {
            var loaded = JsonSerializer.Deserialize<List<ClipItem>>(File.ReadAllText(AppPaths.HistoryFile), Json);
            if (loaded is null) return;
            _items.Clear();
            _items.AddRange(loaded.Where(i => !string.IsNullOrEmpty(i.Text)));
            Trim();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
    }

    /// <summary>Records a copy. Copying something already in the history moves it to the top.</summary>
    public void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength)
            return;

        int index = _items.FindIndex(i => i.Text == text);
        if (index == 0)
            return;

        ClipItem item;
        if (index > 0)
        {
            item = _items[index];
            _items.RemoveAt(index);
            item.CopiedAt = DateTime.UtcNow;
        }
        else
        {
            item = new ClipItem { Text = text };
        }
        _items.Insert(0, item);
        Trim();
        Commit();
    }

    public void Remove(ClipItem item)
    {
        if (_items.Remove(item)) Commit();
    }

    public void TogglePin(ClipItem item)
    {
        item.Pinned = !item.Pinned;
        Trim(); // unpinning can put the list over the limit
        Commit();
    }

    /// <summary>Removes everything except pinned items.</summary>
    public void ClearUnpinned()
    {
        _items.RemoveAll(i => !i.Pinned);
        Commit();
    }

    /// <summary>Applies a changed limit or save setting.</summary>
    public void ApplySettings()
    {
        Trim();
        if (!_settings.SaveHistory)
            DeleteFile();
        Commit();
    }

    private void Trim()
    {
        int unpinned = _items.Count(i => !i.Pinned);
        for (int i = _items.Count - 1; i >= 0 && unpinned > _settings.MaxItems; i--)
        {
            if (_items[i].Pinned) continue;
            _items.RemoveAt(i);
            unpinned--;
        }
    }

    private void Commit()
    {
        Save();
        Changed?.Invoke();
    }

    public void Save()
    {
        if (!_settings.SaveHistory) return;
        try { AppPaths.WriteAtomic(AppPaths.HistoryFile, JsonSerializer.Serialize(_items, Json)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void DeleteFile()
    {
        try { File.Delete(AppPaths.HistoryFile); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
