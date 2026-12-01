// <copyright file="InvalidDataItemValueExceptionTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Exceptions;

using Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Tests for <see cref="InvalidDataItemValueException"/>.
/// </summary>
public sealed class InvalidDataItemValueExceptionTests
{
    /// <summary>
    /// Preserves the source parameter name and describes the invalid value.
    /// </summary>
    /// <param name="paramName">The parameter name supplied by the caller.</param>
    [Theory]
    [InlineData("key")]
    [InlineData("customParameter")]
    [InlineData("")]
    public void ShouldForwardParameterNameAndDescribeFailure(string paramName)
    {
        var exception = new InvalidDataItemValueException("count", "INT", "4.2", paramName);

        exception.ShouldBeAssignableTo<ArgumentException>();
        exception.ParamName.ShouldBe(paramName);
        exception.Message.ShouldBe(new ArgumentException("Data item 'count' has value '4.2', which is not a valid 'INT'.", paramName).Message);
    }

    /// <summary>
    /// Describes a missing value when the value is null.
    /// </summary>
    [Fact]
    public void ShouldDescribeMissingValue()
    {
        var exception = new InvalidDataItemValueException("count", "INT", null, "key");

        exception.Message.ShouldStartWith("Data item 'count' has no value, but a 'INT' value is required.");
    }
}
