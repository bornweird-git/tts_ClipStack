using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace ClipStack;

public sealed class ClipItem : INotifyPropertyChanged
{
    private bool _pinned;
    private DateTime _copiedAt = DateTime.UtcNow;

    public required string Text { get; init; }

    public DateTime CopiedAt
    {
        get => _copiedAt;
        set { _copiedAt = value; Raise(); Raise(nameof(Meta)); }
    }

    public bool Pinned
    {
        get => _pinned;
        set { _pinned = value; Raise(); }
    }

    /// <summary>One or two lines of the text with runs of whitespace collapsed.</summary>
    [JsonIgnore]
    public string Preview
    {
        get
        {
            ReadOnlySpan<char> src = Text.AsSpan(0, Math.Min(Text.Length, 400));
            var sb = new System.Text.StringBuilder(src.Length);
            bool space = false;
            foreach (char c in src)
            {
                if (char.IsWhiteSpace(c)) { space = sb.Length > 0; continue; }
                if (space) { sb.Append(' '); space = false; }
                sb.Append(c);
            }
            return sb.Length == 0 ? "(whitespace)" : sb.ToString();
        }
    }

    [JsonIgnore]
    public string Meta
    {
        get
        {
            int lines = 1;
            foreach (char c in Text) if (c == '\n') lines++;
            string size = lines > 1 ? $"{lines} lines" : $"{Text.Length} chars";
            return $"{size} · {CopiedAt.ToLocalTime():MMM d, h:mm tt}";
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}
