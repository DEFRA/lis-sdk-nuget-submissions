// <copyright file="DataItemTypeMismatchExceptionTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Exceptions;

using Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Tests for <see cref="DataItemTypeMismatchException"/>.
/// </summary>
public sealed class DataItemTypeMismatchExceptionTests
{
    /// <summary>
    /// Preserves the source parameter name and describes the stored and requested types.
    /// </summary>
    /// <param name="paramName">The parameter name supplied by the caller.</param>
    [Theory]
    [InlineData("key")]
    [InlineData("customParameter")]
    [InlineData("")]
    public void ShouldForwardParameterNameAndDescribeFailure(string paramName)
    {
        var exception = new DataItemTypeMismatchException("dob", "DATEONLY", typeof(int), paramName);

        exception.ShouldBeAssignableTo<ArgumentException>();
        exception.ParamName.ShouldBe(paramName);
        exception.Message.ShouldBe(new ArgumentException("Data item 'dob' has type 'DATEONLY', which cannot be read as 'Int32'.", paramName).Message);
    }

    /// <summary>
    /// Names a nullable requested type with a trailing question mark.
    /// </summary>
    [Fact]
    public void ShouldNameNullableRequestedType()
    {
        var exception = new DataItemTypeMismatchException("dob", "DATEONLY", typeof(int?), "key");

        exception.Message.ShouldStartWith("Data item 'dob' has type 'DATEONLY', which cannot be read as 'Int32?'.");
    }
}
