// <copyright file="SubmissionPropertiesRequest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

using System.ComponentModel;

/// <summary>
/// The body of a request that saves a submission's own properties, the data that belongs to the submission rather
/// than to any one animal.
/// </summary>
public sealed class SubmissionPropertiesRequest
{
    /// <summary>Gets the submission's properties. They replace any properties saved before.</summary>
    [Description("The properties of the submission. They replace any properties saved before.")]
    public required DataItem[] Properties { get; init; }
}
