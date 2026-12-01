// <copyright file="DataItemTypeMismatchException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Represents a data item read as a type that does not match the type it stores.
/// </summary>
public sealed class DataItemTypeMismatchException : ArgumentException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataItemTypeMismatchException"/> class.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="type">The type the data item stores.</param>
    /// <param name="requestedType">The type the caller asked for.</param>
    /// <param name="paramName">The name of the parameter carrying the invalid value.</param>
    public DataItemTypeMismatchException(string key, string type, Type requestedType, string paramName)
        : base($"Data item '{key}' has type '{type}', which cannot be read as '{NameOf(requestedType)}'.", paramName)
    {
    }

    private static string? NameOf(Type? type) =>
        type is not null && Nullable.GetUnderlyingType(type) is { } underlying ? $"{underlying.Name}?" : type?.Name;
}
