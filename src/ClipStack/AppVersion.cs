using System.Reflection;

namespace ClipStack;

public static class AppVersion
{
    /// <summary>The version set at build time, {major}.{months}.{days} since 2026-12-15 (see ClipStack.csproj).</summary>
    public static string Current { get; } =
        (typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
         ?? "0.0.0").Split('+')[0]; // drop the "+commit" suffix the SDK adds

    public const string HistoryUrl = "https://github.com/bornweird-git/tts_ClipStack/blob/main/CHANGELOG.md";
}
