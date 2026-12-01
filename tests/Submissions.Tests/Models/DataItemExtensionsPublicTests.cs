// <copyright file="DataItemExtensionsPublicTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Models;

using System.Globalization;
using System.Reflection;
using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;

/// <summary>
/// Tests for <see cref="DataItemExtensionsPublic"/>.
/// </summary>
public sealed class DataItemExtensionsPublicTests
{
    private static readonly MethodInfo GetTypedValue = typeof(DataItemExtensionsPublic)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Single(method => method.Name == "GetDataItemValue" && method.IsGenericMethodDefinition);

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

    /// <summary>
    /// Verifies: GetDataItemValue returns the value of the matching item when the key exists.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldReturnValueWhenKeyExists()
    {
        DataItem[] data = [CreateDataItem("sex", "female"), CreateDataItem("breed", "Hereford")];

        data.GetDataItemValue("breed").ShouldBe("Hereford");
    }

    /// <summary>
    /// Verifies: GetDataItemValue matches keys case-insensitively.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("Breed")]
    [InlineData("BREED")]
    [InlineData("bReEd")]
    public void GetDataItemValueShouldMatchKeyIgnoringCase(string key)
    {
        DataItem[] data = [CreateDataItem("breed", "Hereford")];

        data.GetDataItemValue(key).ShouldBe("Hereford");
    }

    /// <summary>
    /// Verifies: GetDataItemValue returns null when the matching item has a null value.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldReturnNullWhenValueIsNull()
    {
        DataItem[] data = [CreateDataItem("breed", null)];

        data.GetDataItemValue("breed").ShouldBeNull();
    }

    /// <summary>
    /// Verifies: GetDataItemValue works when called on an <see cref="AnimalRequest.Data"/> array.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldWorkOnAnimalRequestData()
    {
        var request = new AnimalRequest
        {
            Status = ItemStatus.Draft,
            Data = [CreateDataItem("sex", "female"), CreateDataItem("breed", "Hereford")],
        };

        request.Data.GetDataItemValue("breed").ShouldBe("Hereford");
    }

    /// <summary>
    /// Verifies: GetDataItemValue throws when the key does not exist.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("colour")]
    [InlineData("breed ")]
    [InlineData("bree")]
    public void GetDataItemValueShouldThrowWhenKeyDoesNotMatch(string key)
    {
        DataItem[] data = [CreateDataItem("breed")];

        var exception = Should.Throw<DataItemNotFoundException>(() => data.GetDataItemValue(key));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue throws when there are no data items.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldThrowWhenArrayIsEmpty()
    {
        DataItem[] data = [];

        var exception = Should.Throw<DataItemNotFoundException>(() => data.GetDataItemValue("breed"));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue rejects a missing key.
    /// </summary>
    /// <param name="key">The invalid key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void GetDataItemValueShouldThrowWhenKeyIsMissing(string? key)
    {
        DataItem[] data = [CreateDataItem("breed")];

        var exception = Should.Throw<DataItemKeyRequiredException>(() => data.GetDataItemValue(key!));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue throws when more than one data item has the key, ignoring case.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldThrowWhenKeyIsDuplicated()
    {
        DataItem[] data = [CreateDataItem("breed"), CreateDataItem("BREED")];

        Should.Throw<InvalidOperationException>(() => data.GetDataItemValue("breed"));
    }

    /// <summary>
    /// Verifies: GetDataItemValue returns null instead of throwing when the key does not exist and throwIfNotFound is false.
    /// </summary>
    [Fact]
    public void GetDataItemValueShouldReturnNullWhenKeyDoesNotMatchAndNotThrowing()
    {
        DataItem[] data = [CreateDataItem("breed")];

        data.GetDataItemValue("colour", throwIfNotFound: false).ShouldBeNull();
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; returns a string item's value unchanged.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldReturnString()
    {
        DataItem[] data = [CreateDataItem("breed", " Hereford ", PropertyTypes.String)];

        data.GetDataItemValue<string>("breed").ShouldBe(" Hereford ");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses a date only item from <c>yyyy-MM-dd</c>.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldParseDateOnly()
    {
        DataItem[] data = [CreateDataItem("dob", "2026-11-01", PropertyTypes.DateOnly)];

        data.GetDataItemValue<DateOnly>("dob").ShouldBe(new DateOnly(2026, 11, 1));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses an ISO 8601 date time item as UTC.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="expected">The expected UTC value, in round-trip format.</param>
    [Theory]
    [InlineData("2026-11-01T09:30:00Z", "2026-11-01T09:30:00.0000000Z")]
    [InlineData("2026-11-01T09:30:00.123Z", "2026-11-01T09:30:00.1230000Z")]
    [InlineData("2026-11-01T09:30:00.1234567Z", "2026-11-01T09:30:00.1234567Z")]
    [InlineData("2026-11-01T09:30:00+01:00", "2026-11-01T08:30:00.0000000Z")]
    [InlineData("2026-11-01T00:30:00+01:00", "2026-10-31T23:30:00.0000000Z")]
    [InlineData("2026-11-01T09:30:00-05:00", "2026-11-01T14:30:00.0000000Z")]
    [InlineData("2026-11-01T09:30:00", "2026-11-01T09:30:00.0000000Z")]
    [InlineData("2026-11-01T09:30Z", "2026-11-01T09:30:00.0000000Z")]
    public void GetTypedDataItemValueShouldParseDateTimeAsUtc(string value, string expected)
    {
        DataItem[] data = [CreateDataItem("seen", value, PropertyTypes.DateTime)];

        var result = data.GetDataItemValue<DateTime>("seen");

        result.Kind.ShouldBe(DateTimeKind.Utc);
        result.ShouldBe(DateTime.Parse(expected, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses an int item.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="expected">The expected parsed value.</param>
    [Theory]
    [InlineData("42", 42)]
    [InlineData("-7", -7)]
    [InlineData("0", 0)]
    [InlineData("2147483647", int.MaxValue)]
    [InlineData("-2147483648", int.MinValue)]
    public void GetTypedDataItemValueShouldParseInt(string value, int expected)
    {
        DataItem[] data = [CreateDataItem("count", value, PropertyTypes.Int)];

        data.GetDataItemValue<int>("count").ShouldBe(expected);
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses a number item as a <see cref="decimal"/>.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="expected">The expected parsed value, as a string so it stays exact.</param>
    [Theory]
    [InlineData("42.5", "42.5")]
    [InlineData("-0.1", "-0.1")]
    [InlineData("10", "10")]
    [InlineData("1.5e2", "150")]
    [InlineData("0.1234567890123456789", "0.1234567890123456789")]
    public void GetTypedDataItemValueShouldParseNumber(string value, string expected)
    {
        DataItem[] data = [CreateDataItem("weight", value, PropertyTypes.Number)];

        data.GetDataItemValue<decimal>("weight").ShouldBe(decimal.Parse(expected, CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses a bool item, ignoring case.
    /// </summary>
    /// <param name="value">The stored value.</param>
    /// <param name="expected">The expected parsed value.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("False", false)]
    [InlineData("TRUE", true)]
    public void GetTypedDataItemValueShouldParseBool(string value, bool expected)
    {
        DataItem[] data = [CreateDataItem("pedigree", value, PropertyTypes.Bool)];

        data.GetDataItemValue<bool>("pedigree").ShouldBe(expected);
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; accepts surrounding white space in int, number and bool values.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="requested">The type that is asked for.</param>
    /// <param name="value">The stored value, with surrounding white space.</param>
    /// <param name="expected">The expected value, in invariant format.</param>
    [Theory]
    [InlineData(PropertyTypes.Int, typeof(int), " 42 ", "42")]
    [InlineData(PropertyTypes.Int, typeof(int), "\t42\n", "42")]
    [InlineData(PropertyTypes.Number, typeof(decimal), " 42.5 ", "42.5")]
    [InlineData(PropertyTypes.Bool, typeof(bool), " true ", "True")]
    public void GetTypedDataItemValueShouldAllowWhiteSpaceAroundNonDateValues(string type, Type requested, string value, string expected)
    {
        DataItem[] data = [CreateDataItem("item", value, type)];

        var result = ReadAs(requested, data, "item");

        result.ShouldBe(Convert.ChangeType(expected, requested, CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; trims surrounding white space from date values before parsing them.
    /// </summary>
    /// <param name="value">The stored value, with surrounding white space.</param>
    [Theory]
    [InlineData(" 2026-11-01")]
    [InlineData("2026-11-01 ")]
    [InlineData("\t2026-11-01\n")]
    public void GetTypedDataItemValueShouldTrimDateOnlyValue(string value)
    {
        DataItem[] data = [CreateDataItem("dob", value, PropertyTypes.DateOnly)];

        data.GetDataItemValue<DateOnly>("dob").ShouldBe(new DateOnly(2026, 11, 1));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; trims surrounding white space from date time values before parsing them.
    /// </summary>
    /// <param name="value">The stored value, with surrounding white space.</param>
    [Theory]
    [InlineData(" 2026-11-01T09:30:00Z")]
    [InlineData("2026-11-01T09:30:00Z ")]
    [InlineData("\t2026-11-01T09:30:00Z\n")]
    public void GetTypedDataItemValueShouldTrimDateTimeValue(string value)
    {
        DataItem[] data = [CreateDataItem("seen", value, PropertyTypes.DateTime)];

        data.GetDataItemValue<DateTime>("seen").ShouldBe(new DateTime(2026, 11, 1, 9, 30, 0, DateTimeKind.Utc));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; only trims date values, so white space inside them, or a value that is
    /// only white space, is still invalid.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="requested">The type that is asked for.</param>
    /// <param name="value">The invalid stored value.</param>
    [Theory]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "2026- 11-01")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "2026 -11-01")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "   ")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-11-01T 09:30:00Z")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-11-01T09:30:00 Z")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "   ")]
    public void GetTypedDataItemValueShouldRejectWhiteSpaceInsideDateValues(string type, Type requested, string value)
    {
        DataItem[] data = [CreateDataItem("item", value, type)];

        var exception = Should.Throw<InvalidDataItemValueException>(() => ReadAs(requested, data, "item"));

        exception.Message.ShouldStartWith($"Data item 'item' has value '{value}', which is not a valid '{type}'.");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; parses with the invariant culture whatever the current culture is.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldIgnoreCurrentCulture()
    {
        DataItem[] data =
        [
            CreateDataItem("weight", "42.5", PropertyTypes.Number),
            CreateDataItem("dob", "2026-11-01", PropertyTypes.DateOnly),
        ];
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            data.GetDataItemValue<decimal>("weight").ShouldBe(42.5m);
            data.GetDataItemValue<DateOnly>("dob").ShouldBe(new DateOnly(2026, 11, 1));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; accepts the nullable form of each stored value type.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="value">The stored value.</param>
    /// <param name="requested">The nullable type that is asked for.</param>
    [Theory]
    [InlineData(PropertyTypes.DateOnly, "2026-11-01", typeof(DateOnly?))]
    [InlineData(PropertyTypes.DateTime, "2026-11-01T09:30:00Z", typeof(DateTime?))]
    [InlineData(PropertyTypes.Int, "42", typeof(int?))]
    [InlineData(PropertyTypes.Number, "42.5", typeof(decimal?))]
    [InlineData(PropertyTypes.Bool, "true", typeof(bool?))]
    public void GetTypedDataItemValueShouldAcceptNullableType(string type, string value, Type requested)
    {
        DataItem[] data = [CreateDataItem("item", value, type)];

        var result = ReadAs(requested, data, "item");

        result.ShouldNotBeNull();
        result.GetType().ShouldBe(Nullable.GetUnderlyingType(requested));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; matches the stored type ignoring case and surrounding white space.
    /// </summary>
    /// <param name="type">The stored type, as sent.</param>
    [Theory]
    [InlineData(" int ")]
    [InlineData("Int")]
    [InlineData("int\t")]
    public void GetTypedDataItemValueShouldNormaliseStoredType(string type)
    {
        DataItem[] data = [CreateDataItem("count", "42", type)];

        data.GetDataItemValue<int>("count").ShouldBe(42);
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; matches keys case-insensitively.
    /// </summary>
    /// <param name="key">The key that is looked up.</param>
    [Theory]
    [InlineData("Count")]
    [InlineData("COUNT")]
    [InlineData("cOuNt")]
    public void GetTypedDataItemValueShouldMatchKeyIgnoringCase(string key)
    {
        DataItem[] data = [CreateDataItem("count", "42", PropertyTypes.Int)];

        data.GetDataItemValue<int>(key).ShouldBe(42);
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; works when called on an <see cref="AnimalRequest.Data"/> array.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldWorkOnAnimalRequestData()
    {
        var request = new AnimalRequest
        {
            Status = ItemStatus.Draft,
            Data = [CreateDataItem("sex", "female"), CreateDataItem("dob", "2026-11-01", PropertyTypes.DateOnly)],
        };

        request.Data.GetDataItemValue<DateOnly>("dob").ShouldBe(new DateOnly(2026, 11, 1));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; returns null for a null value when the requested type allows null.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="requested">The type that is asked for.</param>
    [Theory]
    [InlineData(PropertyTypes.String, typeof(string))]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly?))]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime?))]
    [InlineData(PropertyTypes.Int, typeof(int?))]
    [InlineData(PropertyTypes.Number, typeof(decimal?))]
    [InlineData(PropertyTypes.Bool, typeof(bool?))]
    public void GetTypedDataItemValueShouldReturnNullForNullValueWhenTypeAllowsNull(string type, Type requested)
    {
        DataItem[] data = [CreateDataItem("item", null, type)];

        ReadAs(requested, data, "item").ShouldBeNull();
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws for a null value when the requested type is a non-nullable value type.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="requested">The non-nullable type that is asked for.</param>
    [Theory]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly))]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime))]
    [InlineData(PropertyTypes.Int, typeof(int))]
    [InlineData(PropertyTypes.Number, typeof(decimal))]
    [InlineData(PropertyTypes.Bool, typeof(bool))]
    public void GetTypedDataItemValueShouldThrowForNullValueWhenTypeIsNotNullable(string type, Type requested)
    {
        DataItem[] data = [CreateDataItem("item", null, type)];

        var exception = Should.Throw<InvalidDataItemValueException>(() => ReadAs(requested, data, "item"));

        exception.ParamName.ShouldBe("key");
        exception.Message.ShouldStartWith($"Data item 'item' has no value, but a '{type}' value is required.");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws when the requested type does not match the stored type,
    /// including closely related types it does not convert to.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="value">The stored value.</param>
    /// <param name="requested">The type that is asked for.</param>
    /// <param name="requestedName">How the exception names the requested type.</param>
    [Theory]
    [InlineData(PropertyTypes.String, "Hereford", typeof(int), "Int32")]
    [InlineData(PropertyTypes.DateOnly, "2026-11-01", typeof(int), "Int32")]
    [InlineData(PropertyTypes.DateOnly, "2026-11-01", typeof(DateTime), "DateTime")]
    [InlineData(PropertyTypes.DateTime, "2026-11-01T09:30:00Z", typeof(DateOnly), "DateOnly")]
    [InlineData(PropertyTypes.DateTime, "2026-11-01T09:30:00Z", typeof(DateTimeOffset), "DateTimeOffset")]
    [InlineData(PropertyTypes.Int, "42", typeof(string), "String")]
    [InlineData(PropertyTypes.Int, "42", typeof(long), "Int64")]
    [InlineData(PropertyTypes.Int, "42", typeof(decimal), "Decimal")]
    [InlineData(PropertyTypes.Number, "42", typeof(double), "Double")]
    [InlineData(PropertyTypes.Number, "42", typeof(double?), "Double?")]
    [InlineData(PropertyTypes.Number, "42", typeof(int), "Int32")]
    [InlineData(PropertyTypes.Bool, "true", typeof(string), "String")]
    [InlineData(PropertyTypes.String, "Hereford", typeof(object), "Object")]
    public void GetTypedDataItemValueShouldThrowWhenTypeDoesNotMatch(string type, string value, Type requested, string requestedName)
    {
        DataItem[] data = [CreateDataItem("item", value, type)];

        var exception = Should.Throw<DataItemTypeMismatchException>(() => ReadAs(requested, data, "item"));

        exception.ParamName.ShouldBe("key");
        exception.Message.ShouldStartWith($"Data item 'item' has type '{type}', which cannot be read as '{requestedName}'.");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; checks the type before the value, so a null value of the wrong type still throws a mismatch.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldThrowMismatchForNullValueOfWrongType()
    {
        DataItem[] data = [CreateDataItem("count", null, PropertyTypes.Int)];

        Should.Throw<DataItemTypeMismatchException>(() => data.GetDataItemValue<string>("count"));
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws when the value cannot be parsed as the stored type.
    /// </summary>
    /// <param name="type">The stored type.</param>
    /// <param name="requested">The type that is asked for.</param>
    /// <param name="value">The invalid stored value.</param>
    [Theory]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "01/11/2026")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "2026-1-1")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "2026-11-01T00:00:00")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "2026-02-30")]
    [InlineData(PropertyTypes.DateOnly, typeof(DateOnly), "")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "01/11/2026 09:30")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-11-01 09:30:00Z")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-11-01")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-13-01T09:30:00Z")]
    [InlineData(PropertyTypes.DateTime, typeof(DateTime), "2026-11-01T25:00:00Z")]
    [InlineData(PropertyTypes.Int, typeof(int), "4.2")]
    [InlineData(PropertyTypes.Int, typeof(int), "2147483648")]
    [InlineData(PropertyTypes.Int, typeof(int), "1,000")]
    [InlineData(PropertyTypes.Int, typeof(int), "")]
    [InlineData(PropertyTypes.Number, typeof(decimal), "42,5")]
    [InlineData(PropertyTypes.Number, typeof(decimal), "1,000.5")]
    [InlineData(PropertyTypes.Number, typeof(decimal), "heavy")]
    [InlineData(PropertyTypes.Number, typeof(decimal), "NaN")]
    [InlineData(PropertyTypes.Bool, typeof(bool), "yes")]
    [InlineData(PropertyTypes.Bool, typeof(bool), "1")]
    public void GetTypedDataItemValueShouldThrowWhenValueIsInvalid(string type, Type requested, string value)
    {
        DataItem[] data = [CreateDataItem("item", value, type)];

        var exception = Should.Throw<InvalidDataItemValueException>(() => ReadAs(requested, data, "item"));

        exception.ParamName.ShouldBe("key");
        exception.Message.ShouldStartWith($"Data item 'item' has value '{value}', which is not a valid '{type}'.");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws when the stored type is not supported, including the old <c>DATE</c> type.
    /// </summary>
    /// <param name="type">The unsupported stored type.</param>
    [Theory]
    [InlineData("GUID")]
    [InlineData("DATE")]
    [InlineData("")]
    public void GetTypedDataItemValueShouldThrowWhenStoredTypeIsUnsupported(string type)
    {
        DataItem[] data = [CreateDataItem("item", "x", type)];

        var exception = Should.Throw<UnsupportedDataItemTypeException>(() => data.GetDataItemValue<string>("item"));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws when the key does not exist.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldThrowWhenKeyDoesNotMatch()
    {
        DataItem[] data = [CreateDataItem("count", "42", PropertyTypes.Int)];

        var exception = Should.Throw<DataItemNotFoundException>(() => data.GetDataItemValue<int>("weight"));

        exception.ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; returns null instead of throwing when the key does not exist,
    /// throwIfNotFound is false and the requested type allows null.
    /// </summary>
    /// <param name="requested">The type that is asked for.</param>
    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(DateOnly?))]
    [InlineData(typeof(DateTime?))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(decimal?))]
    [InlineData(typeof(bool?))]
    public void GetTypedDataItemValueShouldReturnNullWhenKeyDoesNotMatchAndNotThrowing(Type requested)
    {
        DataItem[] data = [CreateDataItem("count", "42", PropertyTypes.Int)];

        ReadAs(requested, data, "weight", throwIfNotFound: false).ShouldBeNull();
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; returns the default of a non-nullable value type when the key does not exist
    /// and throwIfNotFound is false.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldReturnDefaultForValueTypeWhenKeyDoesNotMatchAndNotThrowing()
    {
        DataItem[] data = [CreateDataItem("count", "42", PropertyTypes.Int)];

        data.GetDataItemValue<int>("weight", throwIfNotFound: false).ShouldBe(0);
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; rejects a missing key.
    /// </summary>
    /// <param name="key">The invalid key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void GetTypedDataItemValueShouldThrowWhenKeyIsMissing(string? key)
    {
        DataItem[] data = [CreateDataItem("count", "42", PropertyTypes.Int)];

        Should.Throw<DataItemKeyRequiredException>(() => data.GetDataItemValue<int>(key!))
            .ParamName.ShouldBe("key");
    }

    /// <summary>
    /// Verifies: GetDataItemValue&lt;T&gt; throws when more than one data item has the key, ignoring case.
    /// </summary>
    [Fact]
    public void GetTypedDataItemValueShouldThrowWhenKeyIsDuplicated()
    {
        DataItem[] data = [CreateDataItem("count", "1", PropertyTypes.Int), CreateDataItem("COUNT", "2", PropertyTypes.Int)];

        Should.Throw<InvalidOperationException>(() => data.GetDataItemValue<int>("count"));
    }

    private static object? ReadAs(Type requested, DataItem[] data, string key, bool throwIfNotFound = true) =>
        GetTypedValue.MakeGenericMethod(requested)
            .Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, [data, key, throwIfNotFound], CultureInfo.InvariantCulture);

    private static DataItem CreateDataItem(string key, string? value = "value", string type = PropertyTypes.String) => new()
    {
        Key = key,
        Value = value,
        Type = type,
    };
}
