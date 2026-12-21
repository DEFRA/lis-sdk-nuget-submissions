// <copyright file="HubTokenSubmissionUserKeyProviderTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Services;

using Defra.Livestock.Sdk.Submissions.Services;
using Defra.Livestock.Sdk.Submissions.Tests.Support;

/// <summary>Verifies the ready-made hub token provider.</summary>
public sealed class HubTokenSubmissionUserKeyProviderTests
{
    /// <summary>A readable token gives its key.</summary>
    [Fact]
    public void GetUserKeyShouldReturnTheKeyForAValidToken()
    {
        var context = HubTokens.Context(HubTokens.Create("iss", "sub"));
        HubTokenUserKey.TryRead(context, out var expected).ShouldBeTrue();

        new HubTokenSubmissionUserKeyProvider().GetUserKey(context).ShouldBe(expected);
    }

    /// <summary>Without a readable token the provider throws.</summary>
    [Fact]
    public void GetUserKeyShouldThrowWithoutAReadableToken()
    {
        Should.Throw<InvalidOperationException>(() => new HubTokenSubmissionUserKeyProvider().GetUserKey(HubTokens.Context()));
        Should.Throw<InvalidOperationException>(() => new HubTokenSubmissionUserKeyProvider().GetUserKey(HubTokens.Context("a.b.c")));
    }
}
