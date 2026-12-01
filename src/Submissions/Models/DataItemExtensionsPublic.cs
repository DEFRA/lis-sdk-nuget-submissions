// <copyright file="DataItemExtensionsPublic.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Public helpers for working with collections of <see cref="DataItem"/>.
/// </summary>
public static class DataItemExtensionsPublic
{
    private static readonly string[] IsoDateTimeFormats = ["yyyy-MM-ddTHH:mm:ss.FFFFFFFK", "yyyy-MM-ddTHH:mmK"];

    /// <param name="source">The data items to search.</param>
    extension(DataItem[] source)
    {
        /// <summary>
        /// Tries to find the data item with the given key. Keys are compared case-insensitively.
        /// </summary>
        /// <param name="key">The key of the data item to find.</param>
        /// <param name="dataItem">The matching data item, or <see langword="null"/> if none matches.</param>
        /// <returns><see langword="true"/> if a data item with the key was found; otherwise <see langword="false"/>.</returns>
        /// <exception cref="DataItemKeyRequiredException"><paramref name="key"/> is null, empty or whitespace.</exception>
        /// <exception cref="InvalidOperationException">More than one data item has the key.</exception>
        public bool TryGetDataItem(string key, [NotNullWhen(true)] out DataItem? dataItem)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new DataItemKeyRequiredException(nameof(key));
            }

            dataItem = source.SingleOrDefault(x =>
                string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            return dataItem is not null;
        }

        /// <summary>
        /// Gets the value of the data item with the given key. Keys are compared case-insensitively.
        /// </summary>
        /// <param name="key">The key of the data item whose value to return.</param>
        /// <param name="throwIfNotFound">If the item is not found then throw a <see cref="DataItemNotFoundException"/> by default.</param>
        /// <returns>
        /// The value of the matching data item, which may be <see langword="null"/>; or <see langword="null"/> if no item
        /// has the key and <paramref name="throwIfNotFound"/> is <see langword="false"/>.
        /// </returns>
        /// <exception cref="DataItemKeyRequiredException"><paramref name="key"/> is null, empty or whitespace.</exception>
        /// <exception cref="DataItemNotFoundException">No data item has the key and <paramref name="throwIfNotFound"/> is <see langword="true"/>.</exception>
        /// <exception cref="InvalidOperationException">More than one data item has the key.</exception>
        public string? GetDataItemValue(string key, bool throwIfNotFound = true)
        {
            if (!source.TryGetDataItem(key, out var dataItem))
            {
                return throwIfNotFound
                    ? throw new DataItemNotFoundException(key, nameof(key))
                    : null;
            }

            return dataItem.Value;
        }

        /// <summary>
        /// Gets the value of the data item with the given key, parsed as the type the item stores.
        /// Keys are compared case-insensitively.
        /// </summary>
        /// <remarks>
        /// <typeparamref name="T"/> must match the item's <see cref="DataItem.Type"/>:
        /// <list type="table">
        /// <listheader><term>Type</term><description><typeparamref name="T"/></description></listheader>
        /// <item><term><see cref="PropertyTypes.String"/></term><description><see cref="string"/></description></item>
        /// <item><term><see cref="PropertyTypes.DateOnly"/></term><description><see cref="DateOnly"/>, from <c>yyyy-MM-dd</c></description></item>
        /// <item><term><see cref="PropertyTypes.DateTime"/></term><description><see cref="DateTime"/> in UTC, from ISO 8601 such as <c>yyyy-MM-ddTHH:mm:ssZ</c></description></item>
        /// <item><term><see cref="PropertyTypes.Int"/></term><description><see cref="int"/></description></item>
        /// <item><term><see cref="PropertyTypes.Number"/></term><description><see cref="decimal"/></description></item>
        /// <item><term><see cref="PropertyTypes.Bool"/></term><description><see cref="bool"/></description></item>
        /// </list>
        /// Values are parsed with the invariant culture, ignoring surrounding white space. A date time with an offset is converted to UTC, and one without
        /// an offset is taken to be UTC. To read a value that may be null as a value type, ask for
        /// its nullable form, such as <c>GetDataItemValue&lt;int?&gt;("count")</c>.
        /// </remarks>
        /// <typeparam name="T">The type to return the value as.</typeparam>
        /// <param name="key">The key of the data item whose value to return.</param>
        /// <param name="throwIfNotFound">If the item is not found then throw a <see cref="DataItemNotFoundException"/> by default.</param>
        /// <returns>
        /// The parsed value, or <see langword="null"/> when the value is null and <typeparamref name="T"/> allows it.
        /// If no item has the key and <paramref name="throwIfNotFound"/> is <see langword="false"/>, the default of
        /// <typeparamref name="T"/> (<see langword="null"/> for reference and nullable types, such as <c>int?</c>).
        /// </returns>
        /// <exception cref="DataItemKeyRequiredException"><paramref name="key"/> is null, empty or whitespace.</exception>
        /// <exception cref="DataItemNotFoundException">No data item has the key and <paramref name="throwIfNotFound"/> is <see langword="true"/>.</exception>
        /// <exception cref="InvalidOperationException">More than one data item has the key.</exception>
        /// <exception cref="UnsupportedDataItemTypeException">The item's type is not one of the <see cref="PropertyTypes"/>.</exception>
        /// <exception cref="DataItemTypeMismatchException"><typeparamref name="T"/> does not match the item's type.</exception>
        /// <exception cref="InvalidDataItemValueException">
        /// The value cannot be parsed as the item's type, or is null and <typeparamref name="T"/> is a non-nullable value type.
        /// </exception>
        public T? GetDataItemValue<T>(string key, bool throwIfNotFound = true)
        {
            if (!source.TryGetDataItem(key, out var dataItem))
            {
                return throwIfNotFound
                    ? throw new DataItemNotFoundException(key, nameof(key))
                    : default;
            }

            var type = dataItem.Type.Trim().ToUpperInvariant();
            var storedType = ClrTypeOf(type)
                             ?? throw new UnsupportedDataItemTypeException(dataItem.Key, dataItem.Type, nameof(key));

            var requestedType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            if (requestedType != storedType)
            {
                throw new DataItemTypeMismatchException(dataItem.Key, type, typeof(T), nameof(key));
            }

            if (dataItem.Value is null)
            {
                return default(T) is null
                    ? default
                    : throw new InvalidDataItemValueException(dataItem.Key, type, null, nameof(key));
            }

            return (T)(Parse(type, dataItem.Value)
                       ?? throw new InvalidDataItemValueException(dataItem.Key, type, dataItem.Value, nameof(key)));
        }
    }

    private static Type? ClrTypeOf(string type) => type switch
    {
        PropertyTypes.String => typeof(string),
        PropertyTypes.DateOnly => typeof(DateOnly),
        PropertyTypes.DateTime => typeof(DateTime),
        PropertyTypes.Int => typeof(int),
        PropertyTypes.Number => typeof(decimal),
        PropertyTypes.Bool => typeof(bool),
        _ => null,
    };

    private static object? Parse(string type, string value) => type switch
    {
        PropertyTypes.String => value,
        PropertyTypes.DateOnly => DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null,
        PropertyTypes.DateTime => DateTime.TryParseExact(value.Trim(), IsoDateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date) ? date : null,
        PropertyTypes.Int => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null,
        PropertyTypes.Number => decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null,
        PropertyTypes.Bool => bool.TryParse(value, out var flag) ? flag : null,
        _ => null,
    };
}
