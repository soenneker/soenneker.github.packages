using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using System.Linq;
using System.Net.Http;
using Soenneker.GitHub.OpenApiClient.Models;

namespace Soenneker.GitHub.Packages.Tests;

public sealed class RequestTests
{
    [Test]
    public async Task Fetch_all_version_pages_before_deleting(CancellationToken cancellationToken)
    {
        string first = "[" + string.Join(",", Enumerable.Repeat("{}", 99)) + """,{"id":3}]""";
        int step = 0;
        using var client = new LocalGitHubClient(request => ++step switch
        {
            1 when request.Method == HttpMethod.Get => first,
            2 when request.Method == HttpMethod.Get => """[{"id":4}]""",
            3 when request.Method == HttpMethod.Delete && request.RequestUri!.AbsolutePath.EndsWith("/3", StringComparison.Ordinal) => "{}",
            4 when request.Method == HttpMethod.Delete && request.RequestUri!.AbsolutePath.EndsWith("/4", StringComparison.Ordinal) => "{}",
            _ => throw new InvalidOperationException("Unexpected version operation.")
        });
        var util = new GitHubPackagesUtil(NullLogger<GitHubPackagesUtil>.Instance, client);
        await util.DeleteAllVersions("owner", "package", Enum.GetValues<PackagePackageType>()[0], cancellationToken);
        if (client.Calls != 4)
            throw new InvalidOperationException("Expected two pages and two deletes.");
    }
}
