// <copyright file="HubTokenUserKey.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Services;

using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Derives a user key from the hub token the spoke forwards. The token is only decoded: its signature, expiry, issuer and
/// audience are not verified, because the spoke has already done so. Nothing is logged.
/// </summary>
public static class HubTokenUserKey
{
    /// <summary>
    /// The request header that carries the hub token.
    /// </summary>
    public const string HeaderName = "x-lis-jwt-assertion";

    private const int TokenParts = 3;
    private const int PayloadPart = 1;

    /// <summary>
    /// Reads the user key from the hub token on the request.
    /// </summary>
    /// <param name="context">The request.</param>
    /// <param name="userKey">The base64url SHA-256 of the issuer and subject, when the token is readable.</param>
    /// <returns>True when the request carries a readable token with a non-empty <c>iss</c> and <c>sub</c>; otherwise false.</returns>
    public static bool TryRead(HttpContext context, [NotNullWhen(true)] out string? userKey)
    {
        ArgumentNullException.ThrowIfNull(context);
        userKey = null;

        var values = context.Request.Headers[HeaderName];
        if (values.Count != 1 || string.IsNullOrEmpty(values[0]))
        {
            return false;
        }

        var parts = values[0]!.Split('.');
        if (parts.Length != TokenParts || !TryDecode(parts[PayloadPart], out var payload))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !TryGetClaim(document.RootElement, "iss", out var issuer)
                || !TryGetClaim(document.RootElement, "sub", out var subject))
            {
                return false;
            }

            userKey = Derive(issuer, subject);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryDecode(string value, out byte[] bytes)
    {
        try
        {
            bytes = Base64Url.DecodeFromChars(value);
            return true;
        }
        catch (FormatException)
        {
            bytes = [];
            return false;
        }
    }

    private static bool TryGetClaim(JsonElement root, string name, [NotNullWhen(true)] out string? value)
    {
        value = null;
        if (!root.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString();

        // A NUL inside a claim would let two different pairs hash alike, as NUL separates them in the key.
        return !string.IsNullOrWhiteSpace(value) && !value.Contains('\0', StringComparison.Ordinal);
    }

    private static string Derive(string issuer, string subject)
    {
        var bytes = Encoding.UTF8.GetBytes(issuer + "\0" + subject);
        return Base64Url.EncodeToString(SHA256.HashData(bytes));
    }
}
