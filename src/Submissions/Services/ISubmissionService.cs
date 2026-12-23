// <copyright file="ISubmissionService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Services;

using Defra.Livestock.Sdk.Submissions.Models;

/// <summary>
/// The submission process: each user's drafts per CPH, their animals, and submitting them. Every method takes the
/// opaque key of the user the submission belongs to, and treats another user's submission as unknown.
/// </summary>
public interface ISubmissionService
{
    /// <summary>
    /// Lists the user's submissions for the CPH, newest first.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The submissions.</returns>
    Task<SubmissionListResponse> ListAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resumes the user's draft for the CPH, creating one if none exists.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The draft's id and summary.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "ApiDesign",
        "RS0027:API with optional parameter(s) should have the most parameters amongst its public overloads",
        Justification = "Preserves the shipped overload and its optional cancellation token for existing callers.")]
    Task<SubmissionResponse> StartAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resumes the user's draft identified by the key, or the user's draft for the CPH when the key is null, creating one if needed.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="key">The submission id to resume, or null to resume the user's draft for the CPH.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The draft's id and summary.</returns>
    Task<SubmissionResponse> StartAsync(string cph, string userKey, string? key, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the user's open draft for the CPH. Never creates, changes or deletes anything.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The draft's id and summary.</returns>
    Task<SubmissionResponse> GetDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every draft the user has for the CPH and creates a new empty one.
    /// Submissions that are not drafts, other users' drafts and drafts without a user key are left alone.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The new draft's id and summary.</returns>
    Task<SubmissionResponse> ReplaceDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the submission details.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The submission and summary.</returns>
    Task<SubmissionResponse> GetSubmissionAsync(string cph, string userKey, string submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the submission details.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task DeleteSubmissionAsync(string cph, string userKey, string submissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns an animal's data, with empty data if nothing has been saved for it yet.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="animalId">The animal id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The animal id, section name and data.</returns>
    Task<AnimalResponse> GetAnimalAsync(string cph, string userKey, string submissionId, string animalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an animal's data, adding the animal to the draft if it is new.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="animalId">The animal id.</param>
    /// <param name="request">The animal id, section name and data.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task UpsertAnimalAsync(string cph, string userKey, string submissionId, string animalId, AnimalRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces a draft's own properties, the data that belongs to the submission rather than to any one animal.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="request">The properties, which replace any saved before.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task UpsertPropertiesAsync(string cph, string userKey, string submissionId, SubmissionPropertiesRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes an animal from a draft.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="animalId">The animal id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task DeleteAnimalAsync(string cph, string userKey, string submissionId, string animalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Transfers a draft downstream and retains it with submitted status and a timestamp after confirmed receipt.
    /// </summary>
    /// <param name="cph">The county/parish/holding number.</param>
    /// <param name="userKey">The opaque key of the user the submission belongs to.</param>
    /// <param name="submissionId">The submission id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    Task SubmitAsync(string cph, string userKey, string submissionId, CancellationToken cancellationToken = default);
}
