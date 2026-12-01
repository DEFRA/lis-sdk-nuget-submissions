// <copyright file="InvalidDataItemValueException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Represents a data item whose value is not valid for the type it stores.
/// </summary>
public sealed class InvalidDataItemValueException : ArgumentException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InvalidDataItemValueException"/> class.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="type">The type the data item stores.</param>
    /// <param name="value">The invalid value, or <see langword="null"/> when a value is required.</param>
    /// <param name="paramName">The name of the parameter carrying the invalid value.</param>
    public InvalidDataItemValueException(string key, string type, string? value, string paramName)
        : base(
            value is null
                ? $"Data item '{key}' has no value, but a '{type}' value is required."
                : $"Data item '{key}' has value '{value}', which is not a valid '{type}'.",
            paramName)
    {
    }
}
