using Microsoft.Extensions.Logging;
using System;

namespace Soenneker.GitHub.Packages;

internal static class GitHubPackagesLog
{
    internal static readonly Action<ILogger, string?, Exception?> List =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting all packages for owner ({owner})...");

    internal static readonly Action<ILogger, int, Exception?> Count =
        LoggerMessage.Define<int>(LogLevel.Debug, default, "Found {Count} packages");

    internal static readonly Action<ILogger, string?, string?, Exception?> DeleteVersions =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Deleting package ({packageName}) for owner ({owner})...");

    internal static readonly Action<ILogger, int, Exception?> VersionCount =
        LoggerMessage.Define<int>(LogLevel.Debug, default, "Found {Count} versions to delete");

    internal static readonly Action<ILogger, long, string?, Exception?> VersionDeleted =
        LoggerMessage.Define<long, string?>(LogLevel.Debug, default, "Deleted version {VersionId} of package {PackageName}");

    internal static readonly Action<ILogger, string?, Exception?> VersionsDeleted =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Deleted all versions of package {PackageName}");

    internal static readonly Action<ILogger, string?, Exception?> NoVersions =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "No versions found for package {PackageName}");

    internal static readonly Action<ILogger, string?, string?, Exception?> Delete =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Deleting entire package ({packageName}) for owner ({owner})...");

    internal static readonly Action<ILogger, string?, Exception?> Deleted =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully deleted entire package {PackageName}");
}
