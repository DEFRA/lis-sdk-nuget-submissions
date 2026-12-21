// <copyright file="HubTokens.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Support;

using System.Buffers.Text;
using System.Text;
using Defra.Livestock.Sdk.Submissions.Services;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Builds unsigned hub tokens and requests that carry them.
/// </summary>
internal static class HubTokens
{
    public static string Create(string issuer, string subject, string signature = "sig") =>
        FromPayload($$"""{"iss":"{{issuer}}","sub":"{{subject}}"}""", signature);

    public static string FromPayload(string json, string signature = "sig") =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes("""{"alg":"none"}""")) + "."
        + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json)) + "." + signature;

    public static DefaultHttpContext Context(params string[] headerValues)
    {
        var context = new DefaultHttpContext();
        if (headerValues.Length > 0)
        {
            context.Request.Headers[HubTokenUserKey.HeaderName] = headerValues;
        }

        return context;
    }
}
