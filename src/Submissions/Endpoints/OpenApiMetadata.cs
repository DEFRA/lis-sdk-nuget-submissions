// <copyright file="OpenApiMetadata.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Endpoints;

internal static class OpenApiMetadata
{
    public const string Tag = "Submission";

    public static class StartSubmission
    {
        public const string Name = "StartSubmission";
        public const string Summary = "Starts or continues the user's submission for a CPH.";
        public const string Description = "Resumes the draft identified by the key query parameter. Without a key, resumes the user's draft for the CPH, creating one if none exists. Returns its submission id and summary. The CPH is supplied as county, parish and holding route segments. 400 when the CPH is invalid, 404 when the key is unknown or belongs to another CPH or another user, 409 when the selected submission has already been submitted or a new draft cannot be created after retrying.";
    }

    public static class GetDraft
    {
        public const string Name = "GetDraftSubmission";
        public const string Summary = "Gets the user's draft for a CPH.";
        public const string Description = "Returns the user's open draft for the CPH supplied as county, parish and holding route segments, with its properties and animal summaries. Never creates, changes or deletes anything. 400 when the CPH is invalid, 404 when the user has no draft on the CPH.";
    }

    public static class ReplaceDraft
    {
        public const string Name = "ReplaceDraftSubmission";
        public const string Summary = "Replaces the user's draft for a CPH with a new empty one.";
        public const string Description = "Deletes every draft the user has for the CPH supplied as county, parish and holding route segments, and returns a new empty draft with a new submission id. Submitted submissions, other users' drafts and other CPHs are untouched. 400 when the CPH is invalid, 409 when a new draft cannot be created after retrying.";
    }

    public static class GetSubmission
    {
        public const string Name = "GetSubmission";
        public const string Summary = "Gets a submission.";
        public const string Description = "Returns the submission, its properties and animal summaries for the CPH supplied as county, parish and holding route segments. 404 when the submission is unknown or belongs to another CPH or another user.";
    }

    public static class DeleteSubmission
    {
        public const string Name = "DeleteSubmission";
        public const string Summary = "Deletes a submission.";
        public const string Description = "Permanently deletes the submission and all of its data for the CPH supplied as county, parish and holding route segments. 404 when the submission is unknown or belongs to another CPH or another user, 409 when it was changed by another request.";
    }

    public static class GetAnimal
    {
        public const string Name = "GetSubmissionAnimal";
        public const string Summary = "Gets an animal's data.";
        public const string Description = "Returns the animal's status and data from the submission for the CPH supplied as county, parish and holding route segments. 404 when the submission or animal is unknown or the submission belongs to another CPH or another user.";
    }

    public static class UpsertAnimal
    {
        public const string Name = "UpsertSubmissionAnimal";
        public const string Summary = "Saves an animal's data.";
        public const string Description = "Replaces the animal's complete status and data, adding it if new. Both POST and PATCH replace the full animal data; omitted data items are removed. The CPH is supplied as county, parish and holding route segments. 400 for a missing or invalid body or a blank animal id, 404 when the submission is unknown or belongs to another CPH or another user, 409 for a submitted or concurrently changed submission.";
    }

    public static class PatchAnimal
    {
        public const string Name = "PatchSubmissionAnimal";
        public const string Summary = UpsertAnimal.Summary;
        public const string Description = UpsertAnimal.Description;
    }

    public static class UpsertProperties
    {
        public const string Name = "UpsertSubmissionProperties";
        public const string Summary = "Saves a submission's properties.";
        public const string Description = "Replaces the draft's own properties, the data items that belong to the submission rather than to any one animal. Both POST and PATCH replace the full set; omitted properties are removed. The CPH is supplied as county, parish and holding route segments. 400 for a missing or invalid body, 404 when the submission is unknown or belongs to another CPH or another user, 409 for a submitted or concurrently changed submission.";
    }

    public static class PatchProperties
    {
        public const string Name = "PatchSubmissionProperties";
        public const string Summary = UpsertProperties.Summary;
        public const string Description = UpsertProperties.Description;
    }

    public static class DeleteAnimal
    {
        public const string Name = "DeleteAnimal";
        public const string Summary = "Removes an animal from a draft.";
        public const string Description = "Removes the animal and all of its data from the draft for the CPH supplied as county, parish and holding route segments. 404 when the submission or animal is unknown or the submission belongs to another CPH or another user, 409 when the submission has already been submitted or was changed by another request.";
    }

    public static class SubmitSubmission
    {
        public const string Name = "SubmitSubmission";
        public const string Summary = "Submits a draft.";
        public const string Description = "Transfers the draft for the CPH supplied as county, parish and holding route segments downstream and marks the local submission as submitted with a timestamp after confirmed receipt. 400 when it has no animals, 404 when it is unknown or belongs to another CPH or another user, 409 when it has already been submitted or was changed by another request, 503 when the downstream service is unavailable, in which case the submission stays a draft.";
    }

    public static class ListSubmissions
    {
        public const string Name = "ListSubmissions";
        public const string Summary = "Lists the user's submissions for a CPH.";
        public const string Description = "Returns the user's submissions for the CPH, newest first, each with the id and status of its animals. The CPH is supplied as county, parish and holding route segments. 400 when the CPH is invalid.";
    }
}
