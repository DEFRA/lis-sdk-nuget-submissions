// <copyright file="ISubmissionUserKeyProvider.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Services;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Identifies the user each submission call belongs to. The host registers one implementation, which serves the
/// default and every named installation. When the host cannot identify the user it must refuse the request itself,
/// before the submission endpoints run.
/// </summary>
public interface ISubmissionUserKeyProvider
{
    /// <summary>
    /// Returns the key of the user making the request.
    /// </summary>
    /// <param name="context">The request.</param>
    /// <returns>The opaque, non-empty key of the user.</returns>
    string GetUserKey(HttpContext context);
}
