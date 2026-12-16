// <copyright file="DataItemExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

using Defra.Livestock.Sdk.Submissions.Exceptions;

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Usage",
    "CA2208:Instantiate argument exceptions correctly",
    Justification = "The parameter name is part of the error detail callers already receive.")]
internal static class DataItemExtensions
{
    extension(DataItem source)
    {
        public SubmissionDataItemDocument ToSubmissionDataItemDocument()
        {
            if (string.IsNullOrWhiteSpace(source.Key))
            {
                throw new DataItemKeyRequiredException(nameof(source.Key));
            }

            var type = source.Type.Trim().ToUpperInvariant();
            return !PropertyTypes.IsSupported(type)
                ? throw new UnsupportedDataItemTypeException(source.Key, source.Type, nameof(source.Type))
                : new SubmissionDataItemDocument { Key = source.Key, Value = source.Value, Type = type, };
        }
    }

    extension(DataItem[]? source)
    {
        /// <summary>
        /// Validates the data items and converts them to their stored form. Keys are compared ignoring case, matching
        /// how they are read, so keys that differ only by case are duplicates.
        /// </summary>
        /// <param name="paramName">The name of the request property the items came from, used in error details.</param>
        /// <returns>The stored data items, in request order.</returns>
        public List<SubmissionDataItemDocument> ToSubmissionDataItemDocuments(string paramName)
        {
            if (source is null)
            {
                throw new AnimalDataRequiredException(paramName);
            }

            var stored = new List<SubmissionDataItemDocument>(source.Length);
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in source)
            {
                if (item is null)
                {
                    throw new NullDataItemException(paramName);
                }

                var document = item.ToSubmissionDataItemDocument();
                if (!keys.Add(document.Key))
                {
                    throw new DuplicateDataItemException(document.Key, paramName);
                }

                stored.Add(document);
            }

            return stored;
        }
    }
}
