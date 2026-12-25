using System.Reflection;

namespace Courier;

internal static class BuildMetadata
{
    public static string InformationalVersion { get; } =
        typeof(BuildMetadata).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "Beta Build 000000000";

    public static string Display => InformationalVersion.Replace(" Build ", " · Build ");
}
