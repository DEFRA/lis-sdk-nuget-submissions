// <copyright file="AnimalRequestExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Models;

internal static class AnimalRequestExtensions
{
    extension(AnimalRequest source)
    {
        public SubmissionAnimalDocument ToSubmissionAnimalDocument(string animalId)
        {
            return new SubmissionAnimalDocument
            {
                AnimalId = animalId,
                Status = source.Status,
                Data = source.Data.ToSubmissionDataItemDocuments(nameof(source.Data)),
            };
        }
    }
}
