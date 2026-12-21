// <copyright file="HubTokenEndpointTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Endpoints;

using System.Net;
using System.Text.Json;
using Defra.Livestock.Sdk.Submissions.Services;
using Defra.Livestock.Sdk.Submissions.Tests.Support;

/// <summary>Verifies the endpoints separate users by the hub token.</summary>
public sealed class HubTokenEndpointTests
{
    private const string StartUrl = "/submission/12/345/6789/start";

    /// <summary>Different tokens get different drafts, and one cannot read the other's.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task DifferentTokensShouldGetSeparateDrafts()
    {
        await using var host = await SubmissionTestHost.StartAsync(useHubToken: true);
        var first = await StartAsync(host, HubTokens.Create("iss", "user-1"));
        var second = await StartAsync(host, HubTokens.Create("iss", "user-2"));

        first.ShouldNotBe(second);
        using var read = await SendAsync(host, $"/submission/12/345/6789/{second}", HubTokens.Create("iss", "user-1"));
        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<string> StartAsync(SubmissionTestHost host, string token)
    {
        using var response = await SendAsync(host, StartUrl, token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("submission-id").GetString()!;
    }

    private static async Task<HttpResponseMessage> SendAsync(SubmissionTestHost host, string url, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(HubTokenUserKey.HeaderName, token);
        return await host.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
