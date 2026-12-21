using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;
using Soenneker.Extensions.String;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using Soenneker.GitHub.ClientUtil.Abstract;
using Soenneker.GitHub.OpenApiClient;
using Soenneker.GitHub.OpenApiClient.Users.Item.Packages;
using Soenneker.GitHub.OpenApiClient.Models;
using Soenneker.GitHub.Packages.Abstract;

namespace Soenneker.GitHub.Packages;

/// <inheritdoc cref="IGitHubPackagesUtil" />
public sealed class GitHubPackagesUtil : IGitHubPackagesUtil
{
    private readonly ILogger<GitHubPackagesUtil> _logger;
    private readonly IGitHubOpenApiClientUtil _gitHubClientUtil;
    private const int _maximumPerPage = 100;

    public GitHubPackagesUtil(ILogger<GitHubPackagesUtil> logger, IGitHubOpenApiClientUtil gitHubClientUtil)
    {
        _logger = logger;
        _gitHubClientUtil = gitHubClientUtil;
    }

    public async ValueTask<List<Package>> GetAllForUser(string owner, PackagePackageType packageType, CancellationToken cancellationToken = default)
    {
        GitHubPackagesLog.List(_logger, owner, null);

        GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken).NoSync();

        List<Package>? result = null;
        var page = 1;

        var endpoint = client.Users[owner].Packages;
        Action<RequestConfiguration<PackagesRequestBuilder.PackagesRequestBuilderGetQueryParameters>> configurePage = config =>
        {
            config.QueryParameters.PackageType = (PackagesListPackagesForUserPackageTypeParameter) packageType;
            config.QueryParameters.Page = page;
            config.QueryParameters.PerPage = _maximumPerPage;
        };

        while (true)
        {
            List<Package>? packages = await endpoint.GetAsync(configurePage, cancellationToken).NoSync();

            if (packages is null || packages.Count == 0)
                break;

            GitHubPackagesLog.Count(_logger, packages.Count, null);

            if (result == null) result = packages;
            else result.AddRange(packages);

            if (packages.Count < _maximumPerPage)
                break;

            page++;
        }

        return result ?? [];
    }

    public async ValueTask DeleteAllVersions(string owner, string packageName, PackagePackageType packageType, CancellationToken cancellationToken = default)
    {
        GitHubPackagesLog.DeleteVersions(_logger, packageName, owner, null);

        try
        {
            GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken).NoSync();
            string packageTypePath = packageType.ToString().ToLowerInvariantFast();
            // Finish pagination before deleting anything, retaining only the IDs.
            List<long>? versionIds = null;
            int versionCount = 0;
            var endpoint = client.Users[owner].Packages[packageTypePath][packageName].Versions;
            string versionsPrefix = $"https://api.github.com/users/{Uri.EscapeDataString(owner)}/packages/{packageTypePath}/{Uri.EscapeDataString(packageName)}/versions?page=";
            var page = 1;

            while (true)
            {
                string versionsUrl = $"{versionsPrefix}{page}&per_page={_maximumPerPage}";
                List<PackageVersion>? pageVersions = await endpoint
                    .WithUrl(versionsUrl)
                    .GetAsync(cancellationToken: cancellationToken)
                    .NoSync();

                if (pageVersions == null || pageVersions.Count == 0)
                    break;

                versionCount += pageVersions.Count;
                versionIds ??= new List<long>(pageVersions.Count);
                foreach (PackageVersion version in pageVersions)
                {
                    if (version.Id is long id)
                        versionIds.Add(id);
                }

                if (pageVersions.Count < _maximumPerPage)
                    break;

                page++;
            }

            if (versionIds is not null)
            {
                GitHubPackagesLog.VersionCount(_logger, versionCount, null);
                List<Exception>? failures = null;

                foreach (long id in versionIds)
                {
                    try
                    {
                        await endpoint[id]
                            .DeleteAsync(cancellationToken: cancellationToken)
                            .NoSync();
                        GitHubPackagesLog.VersionDeleted(_logger, id, packageName, null);
                    }
                    catch (Exception versionEx)
                    {
                        _logger.LogWarning(versionEx, "Failed to delete version {VersionId} of package {PackageName}", id, packageName);
                        (failures ??= []).Add(versionEx);
                    }
                }

                if (failures is not null)
                    throw new AggregateException($"Failed to delete {failures.Count} version(s) of package {packageName}.", failures);

                GitHubPackagesLog.VersionsDeleted(_logger, packageName, null);
            }
            else
            {
                GitHubPackagesLog.NoVersions(_logger, packageName, null);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete package {PackageName}", packageName);
            throw;
        }
    }

    public async ValueTask Delete(string owner, string packageName, PackagePackageType packageType, CancellationToken cancellationToken = default)
    {
        GitHubPackagesLog.Delete(_logger, packageName, owner, null);

        try
        {
            GitHubOpenApiClient client = await _gitHubClientUtil.Get(cancellationToken).NoSync();
            string packageTypePath = packageType.ToString().ToLowerInvariantFast();
            await client.Users[owner].Packages[packageTypePath][packageName].DeleteAsync(cancellationToken: cancellationToken).NoSync();

            GitHubPackagesLog.Deleted(_logger, packageName, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete package {PackageName}", packageName);
            throw;
        }
    }
}
