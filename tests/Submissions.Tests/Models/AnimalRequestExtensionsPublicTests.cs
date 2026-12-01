// <copyright file="AnimalRequestExtensionsPublicTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Models;

using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;

/// <summary>
/// Tests for <see cref="AnimalRequestExtensionsPublic"/>.
/// </summary>
public sealed class AnimalRequestExtensionsPublicTests
{
    /// <summary>
    /// Verifies: TryGetDataItem returns true and the matching item when the key exists.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldReturnMatchingItemWhenKeyExists()
    {
        var expected = CreateDataItem("breed");
        var request = CreateRequest(CreateDataItem("sex"), expected, CreateDataItem("dateOfBirth"));

        var found = request.TryGetDataItem("breed", out var dataItem);

        found.ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    /// <summary>
    /// Verifies: TryGetDataItem returns false and a null item when the key does not exist.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("colour")]
    [InlineData("Breed")]
    [InlineData("breed ")]
    public void TryGetDataItemShouldReturnFalseWhenKeyDoesNotMatch(string key)
    {
        var request = CreateRequest(CreateDataItem("breed"));

        var found = request.TryGetDataItem(key, out var dataItem);

        found.ShouldBeFalse();
        dataItem.ShouldBeNull();
    }

    /// <summary>
    /// Verifies: TryGetDataItem returns false when the request has no data items.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldReturnFalseWhenRequestHasNoData()
    {
        var request = CreateRequest();

        var found = request.TryGetDataItem("breed", out var dataItem);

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
        var request = CreateRequest(CreateDataItem("breed"));

        var exception = Should.Throw<DataItemKeyRequiredException>(() => request.TryGetDataItem(key!, out _));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: TryGetDataItem throws when more than one data item has the key.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldThrowWhenKeyIsDuplicated()
    {
        var request = CreateRequest(CreateDataItem("breed"), CreateDataItem("breed"));

        var exception = Should.Throw<DuplicateDataItemException>(() => request.TryGetDataItem("breed", out _));

        exception.ParamName.ShouldBe(nameof(AnimalRequest.Data));
        exception.Message.ShouldContain("'breed'");
    }

    /// <summary>
    /// Verifies: TryGetDataItem only rejects duplicates of the key being looked up.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldIgnoreDuplicatesOfOtherKeys()
    {
        var expected = CreateDataItem("breed");
        var request = CreateRequest(CreateDataItem("sex"), CreateDataItem("sex"), expected);

        request.TryGetDataItem("breed", out var dataItem).ShouldBeTrue();
        dataItem.ShouldBeSameAs(expected);
    }

    /// <summary>
    /// Verifies: TryGetDataItem throws when the request contains a null data item.
    /// </summary>
    [Fact]
    public void TryGetDataItemShouldThrowWhenDataContainsNull()
    {
        var request = CreateRequest(CreateDataItem("breed"), null!);

        var exception = Should.Throw<NullDataItemException>(() => request.TryGetDataItem("breed", out _));

        exception.ParamName.ShouldBe(nameof(AnimalRequest.Data));
    }

    /// <summary>
    /// Verifies: ContainsDataItem returns true when the key exists.
    /// </summary>
    [Fact]
    public void ContainsDataItemShouldReturnTrueWhenKeyExists()
    {
        var request = CreateRequest(CreateDataItem("sex"), CreateDataItem("breed"));

        request.ContainsDataItem("breed").ShouldBeTrue();
    }

    /// <summary>
    /// Verifies: ContainsDataItem returns false when the key does not exist.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("colour")]
    [InlineData("BREED")]
    public void ContainsDataItemShouldReturnFalseWhenKeyDoesNotMatch(string key)
    {
        var request = CreateRequest(CreateDataItem("breed"));

        request.ContainsDataItem(key).ShouldBeFalse();
    }

    /// <summary>
    /// Verifies: ContainsDataItem returns false when the request has no data items.
    /// </summary>
    [Fact]
    public void ContainsDataItemShouldReturnFalseWhenRequestHasNoData()
    {
        CreateRequest().ContainsDataItem("breed").ShouldBeFalse();
    }

    /// <summary>
    /// Verifies: ContainsDataItem rejects a missing key.
    /// </summary>
    /// <param name="key">The invalid key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void ContainsDataItemShouldThrowWhenKeyIsMissing(string? key)
    {
        var request = CreateRequest(CreateDataItem("breed"));

        var exception = Should.Throw<DataItemKeyRequiredException>(() => request.ContainsDataItem(key!));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: ContainsDataItem throws when more than one data item has the key.
    /// </summary>
    [Fact]
    public void ContainsDataItemShouldThrowWhenKeyIsDuplicated()
    {
        var request = CreateRequest(CreateDataItem("breed"), CreateDataItem("breed"));

        var exception = Should.Throw<DuplicateDataItemException>(() => request.ContainsDataItem("breed"));

        exception.ParamName.ShouldBe(nameof(AnimalRequest.Data));
        exception.Message.ShouldContain("'breed'");
    }

    /// <summary>
    /// Verifies: ContainsDataItem throws when the request contains a null data item.
    /// </summary>
    [Fact]
    public void ContainsDataItemShouldThrowWhenDataContainsNull()
    {
        var request = CreateRequest(null!, CreateDataItem("breed"));

        var exception = Should.Throw<NullDataItemException>(() => request.ContainsDataItem("breed"));

        exception.ParamName.ShouldBe(nameof(AnimalRequest.Data));
    }

    private static AnimalRequest CreateRequest(params DataItem[] data) => new()
    {
        Status = ItemStatus.Draft,
        Data = data,
    };

    private static DataItem CreateDataItem(string key) => new()
    {
        Key = key,
        Value = "value",
        Type = PropertyTypes.String,
    };
}
