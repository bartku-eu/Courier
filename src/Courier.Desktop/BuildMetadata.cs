using System.Reflection;

namespace Courier;

internal static class BuildMetadata
{
    static readonly string[] Parts =
        (typeof(BuildMetadata).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "RC Build 000000000")
        .Split(" Build ", 2, StringSplitOptions.None);

    public static string InformationalVersion =>
        typeof(BuildMetadata).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "RC Build 000000000";

    public static string Version => Parts.Length == 2 ? Parts[0] : InformationalVersion;
    public static string Phase => Version;
    public static string BuildId => Parts.Length == 2 ? Parts[1] : "000000000";
    public static string Display => $"{Version} · Build {BuildId}";
}
