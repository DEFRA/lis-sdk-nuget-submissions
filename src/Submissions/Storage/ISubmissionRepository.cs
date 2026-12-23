// <copyright file="ISubmissionRepository.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Storage;

using Defra.Livestock.Sdk.Submissions.Models;

/// <summary>
/// Stores submissions.
/// </summary>
internal interface ISubmissionRepository
{
    /// <summary>
    /// Finds a user's latest draft for a CPH. Drafts stored without a user key never match.
    /// </summary>
    /// <param name="cph">The county parish holding number.</param>
    /// <param name="userKey">The opaque key of the user the draft belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The latest draft, or null when the user has no draft on the CPH.</returns>
    Task<SubmissionDocument?> FindDraftAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every draft of a user for a CPH. Other statuses, other users' drafts and drafts without a user key are retained.
    /// </summary>
    /// <param name="cph">The county parish holding number.</param>
    /// <param name="userKey">The opaque key of the user the drafts belong to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The hash ids of the deleted drafts, empty when there were none.</returns>
    Task<IReadOnlyCollection<string>> DeleteDraftsAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a new draft.
    /// </summary>
    /// <param name="submission">The draft.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>False when another submission already has the hash id, or the user already has a draft on the CPH.</returns>
    Task<bool> TryInsertDraftAsync(SubmissionDocument submission, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a submission by its hash id.
    /// </summary>
    /// <param name="hashId">The submission hash id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The submission, or null when no matching submission exists.</returns>
    Task<SubmissionDocument?> GetByHashIdAsync(string hashId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists a user's submissions for a CPH, ordered by creation date from newest to oldest.
    /// Submissions stored without a user key never match.
    /// </summary>
    /// <param name="cph">The county parish holding number.</param>
    /// <param name="userKey">The opaque key of the user the submissions belong to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The user's submissions for the CPH, or an empty collection when none exist.</returns>
    Task<IReadOnlyCollection<SubmissionDocument>> ListAsync(string cph, string userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a draft, as long as it is still a draft at <paramref name="expectedVersion"/>.
    /// </summary>
    /// <param name="submission">The changed draft.</param>
    /// <param name="expectedVersion">The version that was read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>False when the stored submission has changed since it was read.</returns>
    Task<bool> TryReplaceDraftAsync(SubmissionDocument submission, int expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Deletes a submission, as long as it is still at <paramref name="expectedVersion"/>.</summary>
    /// <param name="id">The internal submission id.</param>
    /// <param name="expectedVersion">The version that was read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>False when the stored submission has changed since it was read, or no longer exists.</returns>
    Task<bool> TryDeleteAsync(string id, int expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Deletes drafts created on or before the UTC cutoff. Other statuses are retained.</summary>
    /// <param name="cutoffUtc">The inclusive creation date cutoff.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of deleted drafts.</returns>
    Task<long> DeleteExpiredDraftsAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);

    /// <summary>Deletes only the confirmed submitted version, retaining drafts and errors.</summary>
    /// <param name="id">The internal submission id.</param>
    /// <param name="expectedVersion">The submitted version.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether that submitted version was deleted.</returns>
    Task<bool> DeleteSubmittedAsync(string id, int expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Deletes error submissions created on or before the UTC cutoff. Other statuses are retained.</summary>
    /// <param name="cutoffUtc">The inclusive creation date cutoff.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of deleted errors.</returns>
    Task<long> DeleteExpiredErrorsAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);

    /// <summary>Deletes submitted records whose submission timestamp is on or before the cutoff. Missing timestamps are retained.</summary>
    /// <param name="cutoffUtc">The inclusive UTC submission timestamp cutoff.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of deleted submissions.</returns>
    Task<long> DeleteExpiredSubmittedAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
}
