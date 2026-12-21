// <copyright file="HubTokenSubmissionUserKeyProvider.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Services;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Identifies the user from the hub token the spoke forwards, as read by <see cref="HubTokenUserKey"/>.
/// </summary>
public sealed class HubTokenSubmissionUserKeyProvider : ISubmissionUserKeyProvider
{
    /// <inheritdoc/>
    public string GetUserKey(HttpContext context)
    {
        return HubTokenUserKey.TryRead(context, out var userKey)
            ? userKey
            : throw new InvalidOperationException(
                "The request carries no readable user token. The host must refuse such requests before the endpoint runs, "
                + "for example with an endpoint filter that answers 401 when HubTokenUserKey.TryRead returns false.");
    }
}
