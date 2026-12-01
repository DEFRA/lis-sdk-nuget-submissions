// <copyright file="DataItemExtensionsPublicTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Models;

using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;

/// <summary>
/// Tests for <see cref="DataItemExtensionsPublic"/>.
/// </summary>
public sealed class DataItemExtensionsPublicTests
{
    /// <summary>
    /// Verifies: TryGetDataItem returns true and the matching item when the key exists.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldReturnMatchingItemWhenKeyExists()
    {
        var expected = CreateDataItem("breed");
        DataItem[] data = [CreateDataItem("sex"), expected, CreateDataItem("dateOfBirth")];

        var found = data.TryGetDataItem("breed", out var dataItem);

        found.ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    /// <summary>
    /// Verifies: TryGetDataItem matches keys case-insensitively.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("Breed")]
    [InlineData("BREED")]
    [InlineData("bReEd")]
    public void TryGetDataItemShouldMatchKeyIgnoringCase(string key)
    {
        var expected = CreateDataItem("breed");
        DataItem[] data = [expected];

        var found = data.TryGetDataItem(key, out var dataItem);

        found.ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    /// <summary>
    /// Verifies: TryGetDataItem works when called on an <see cref="AnimalRequest.Data"/> array.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldWorkOnAnimalRequestData()
    {
        var expected = CreateDataItem("breed");
        var request = new AnimalRequest
        {
            Status = ItemStatus.Draft,
            Data = [CreateDataItem("sex"), expected],
        };

        request.Data.TryGetDataItem("breed", out var dataItem).ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    /// <summary>
    /// Verifies: TryGetDataItem returns false and a null item when the key does not exist.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("colour")]
    [InlineData("breed ")]
    [InlineData("bree")]
    public void TryGetDataItemShouldReturnFalseWhenKeyDoesNotMatch(string key)
    {
        DataItem[] data = [CreateDataItem("breed")];

        var found = data.TryGetDataItem(key, out var dataItem);

        found.ShouldBeFalse();
        dataItem.ShouldBeNull();
    }

    /// <summary>
    /// Verifies: TryGetDataItem returns false when there are no data items.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldReturnFalseWhenArrayIsEmpty()
    {
        DataItem[] data = [];

        var found = data.TryGetDataItem("breed", out var dataItem);

        found.ShouldBeFalse();
        dataItem.ShouldBeNull();
    }

    /// <summary>
    /// Verifies: TryGetDataItem rejects a missing key.
    /// </summary>
    /// <param name="key">The invalid key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void TryGetDataItemShouldThrowWhenKeyIsMissing(string? key)
    {
        DataItem[] data = [CreateDataItem("breed")];

        var exception = Should.Throw<DataItemKeyRequiredException>(() => data.TryGetDataItem(key!, out _));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: TryGetDataItem throws when more than one data item has the key.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldThrowWhenKeyIsDuplicated()
    {
        DataItem[] data = [CreateDataItem("breed"), CreateDataItem("breed")];

        Should.Throw<InvalidOperationException>(() => data.TryGetDataItem("breed", out _));
    }

    /// <summary>
    /// Verifies: TryGetDataItem treats keys differing only by case as duplicates.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldThrowWhenKeyIsDuplicatedWithDifferentCase()
    {
        DataItem[] data = [CreateDataItem("breed"), CreateDataItem("BREED")];

        Should.Throw<InvalidOperationException>(() => data.TryGetDataItem("Breed", out _));
    }

    /// <summary>
    /// Verifies: TryGetDataItem only rejects duplicates of the key being looked up.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldIgnoreDuplicatesOfOtherKeys()
    {
        var expected = CreateDataItem("breed");
        DataItem[] data = [CreateDataItem("sex"), CreateDataItem("sex"), expected];

        data.TryGetDataItem("breed", out var dataItem).ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    private static DataItem CreateDataItem(string key) => new()
    {
        Key = key,
        Value = "value",
        Type = PropertyTypes.String,
    };
}
