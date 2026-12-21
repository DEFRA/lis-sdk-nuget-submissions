// <copyright file="StubSubmissionUserKeyProvider.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Support;

using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Takes the user key from a test-only header, so each test request can act as a different user.
/// </summary>
internal sealed class StubSubmissionUserKeyProvider : ISubmissionUserKeyProvider
{
    public const string HeaderName = "x-test-user-key";

    public string GetUserKey(HttpContext context) => context.Request.Headers[HeaderName].ToString();
}
