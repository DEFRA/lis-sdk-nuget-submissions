// <copyright file="AnimalRequestExtensionsPublic.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

using Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Provides extension members for looking up <see cref="DataItem"/> entries
/// on an <see cref="AnimalRequest"/> by key.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Usage",
    "CA2208:Instantiate argument exceptions correctly",
    Justification = "The parameter name is part of the error detail callers already receive.")]
public static class AnimalRequestExtensionsPublic
{
    /// <param name="source">The <see cref="AnimalRequest"/> whose <see cref="AnimalRequest.Data"/> collection is searched.</param>
    extension(AnimalRequest source)
    {
        /// <summary>
        /// Attempts to get the <see cref="DataItem"/> with the specified key from the request's data items.
        /// </summary>
        /// <param name="key">The key of the data item to find. Matching is exact and case-sensitive.</param>
        /// <param name="dataItem">
        /// When this method returns, contains the matching <see cref="DataItem"/> if one was found;
        /// otherwise, <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a data item with the specified key was found; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="DataItemKeyRequiredException">
        /// Thrown when <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.
        /// </exception>
        /// <exception cref="NullDataItemException">
        /// Thrown when the request's <see cref="AnimalRequest.Data"/> contains a <see langword="null"/> item.
        /// </exception>
        /// <exception cref="DuplicateDataItemException">
        /// Thrown when more than one data item has the specified key.
        /// </exception>
        public bool TryGetDataItem(string key, out DataItem? dataItem)
        {
            dataItem = source.FindDataItem(key);
            return dataItem != null;
        }

        /// <summary>
        /// Determines whether the request contains a <see cref="DataItem"/> with the specified key.
        /// </summary>
        /// <param name="key">The key of the data item to look for. Matching is exact and case-sensitive.</param>
        /// <returns>
        /// <see langword="true"/> if a data item with the specified key exists; otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="DataItemKeyRequiredException">
        /// Thrown when <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.
        /// </exception>
        /// <exception cref="NullDataItemException">
        /// Thrown when the request's <see cref="AnimalRequest.Data"/> contains a <see langword="null"/> item.
        /// </exception>
        /// <exception cref="DuplicateDataItemException">
        /// Thrown when more than one data item has the specified key.
        /// </exception>
        public bool ContainsDataItem(string key)
        {
            return source.FindDataItem(key) != null;
        }

        /// <summary>
        /// Finds the single <see cref="DataItem"/> with the specified key.
        /// </summary>
        /// <param name="key">The key of the data item to find.</param>
        /// <returns>The matching <see cref="DataItem"/>, or <see langword="null"/> if none exists.</returns>
        /// <exception cref="DataItemKeyRequiredException">
        /// Thrown when <paramref name="key"/> is <see langword="null"/>, empty, or white space.
        /// </exception>
        /// <exception cref="NullDataItemException">
        /// Thrown when the request's <see cref="AnimalRequest.Data"/> contains a <see langword="null"/> item.
        /// </exception>
        /// <exception cref="DuplicateDataItemException">
        /// Thrown when more than one data item has the specified key.
        /// </exception>
        private DataItem? FindDataItem(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new DataItemKeyRequiredException(nameof(key));
            }

            DataItem? match = null;
            foreach (var item in source.Data)
            {
                if (item is null)
                {
                    throw new NullDataItemException(nameof(source.Data));
                }

                if (!string.Equals(item.Key, key, StringComparison.Ordinal))
                {
                    continue;
                }

                if (match is not null)
                {
                    throw new DuplicateDataItemException(key, nameof(source.Data));
                }

                match = item;
            }

            return match;
        }
    }
}
