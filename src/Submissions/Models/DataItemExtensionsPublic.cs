// <copyright file="DataItemExtensionsPublic.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

using Defra.Livestock.Sdk.Submissions.Exceptions;

/// <summary>
/// Public helpers for working with collections of <see cref="DataItem"/>.
/// </summary>
public static class DataItemExtensionsPublic
{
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
        public bool TryGetDataItem(string key, out DataItem? dataItem)
        {
           if (string.IsNullOrWhiteSpace(key))
           {
               throw new DataItemKeyRequiredException(nameof(key));
           }

           dataItem = source.SingleOrDefault(x =>
               string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
           return dataItem is not null;
       }
    }
}
