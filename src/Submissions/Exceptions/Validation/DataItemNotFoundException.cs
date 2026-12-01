// <copyright file="DataItemNotFoundException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Represents a data item that was not found.
/// </summary>
public sealed class DataItemNotFoundException : ArgumentException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataItemNotFoundException"/> class.
    /// </summary>
    /// <param name="key">The key that was not found.</param>
    /// <param name="paramName">The name of the parameter carrying the invalid value.</param>
    public DataItemNotFoundException(string key, string paramName)
        : base($"Data item '{key}' was not found.", paramName)
    {
    }
}
