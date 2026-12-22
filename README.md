# lis-sdk-nuget-submissions

Part of the Livestock Information Service (LIS), which lets livestock keepers, owners, agents and
delegates record and manage their animals.

`Defra.Livestock.Sdk.Submissions` is the submission process shared by the LIS BE4FE services: draft submissions per
CPH stored in MongoDB, the submission's own properties and its animals as typed data items, the BFF framework `/submission` endpoints, and the hook
that transfers a completed submission downstream.

Used by: [be4fe-cattle-register](https://github.com/DEFRA/lis-be4fe-cattle-register) (birth) and
[be4fe-cattle-death](https://github.com/DEFRA/lis-be4fe-cattle-death) (death).

## Installation

```bash
dotnet add package Defra.Livestock.Sdk.Submissions
```

The package targets `net10.0` and depends on `Defra.Livestock.Sdk.Core`, `MongoDB.Driver` and the ASP.NET Core shared
framework.

## Usage

```csharp
using Defra.Livestock.Sdk.Submissions;
using Defra.Livestock.Sdk.Submissions.Endpoints;
using Defra.Livestock.Sdk.Submissions.Services;

// The host owns its Mongo connection and supplies the database.
services.AddSingleton(provider => provider.GetRequiredService<IMongoDbClientFactory>().GetDatabase());

services.AddSubmissions();                                                      // repository, service, options
services.AddSingleton<ISubmissionTransfer, NotConfiguredSubmissionTransfer>();  // or the host's own transfer
builder.Services.AddSingleton<ISubmissionUserKeyProvider, MyUserKeyProvider>();

// The host adds its own authorization to the group returned.
app.MapSubmissionEndpoints().RequireAuthorization(policy);
```

`AddSubmissions(options => options.CollectionName = "...")` changes the collection, `submissions` by default.
`MapSubmissionEndpoints("prefix")` changes the route prefix, `submission` by default.

The host registers one `ISubmissionUserKeyProvider`, which serves the default and every named installation; start-up
fails without one. It returns an opaque, non-empty key for the user making the request. The host must refuse a request
it cannot identify a user for (401) before the endpoint runs, for example in an endpoint filter on the group that
`MapSubmissionEndpoints` returns; a provider that returns an empty key causes a 500. The package never logs the key.

The package ships a ready-made provider. `services.AddHubTokenSubmissionUserKey()` registers
`HubTokenSubmissionUserKeyProvider` (with `TryAddSingleton`, so a provider the host registered first wins; it is not
registered by `AddSubmissions` or `AddNamedSubmissions`). It reads the hub token the spoke forwards in the
`x-lis-jwt-assertion` header. The token is only decoded, not verified: the signature, expiry, issuer and audience are
not checked, because the spoke has already done so. The key is the base64url SHA-256 of `<iss>:<sub>`, so
no claim is stored or logged. A host can instead register its own `ISubmissionUserKeyProvider`.

The provider throws `InvalidOperationException` when the request has no readable token, so refuse those requests first:

```csharp
services.AddHubTokenSubmissionUserKey();

app.MapSubmissionEndpoints().AddEndpointFilter(async (context, next) =>
    HubTokenUserKey.TryRead(context.HttpContext, out _)
        ? await next(context)
        : Results.Unauthorized());
```

### Multiple installations in one host

Use a named installation for each independent workflow. Each has its own Mongo collection, transfer implementation,
retention options, scoped submission service, and cleanup worker. Existing `AddSubmissions()` and
`MapSubmissionEndpoints()` remain available for a single default installation and may coexist with named ones.

```csharp
services.AddNamedSubmissions<RegisterSubmissionTransfer>("register", options =>
{
    options.DraftExpiry = TimeSpan.FromDays(30);
});
services.AddNamedSubmissions<VetcheckSubmissionTransfer>("vetcheck", options =>
{
    options.DraftExpiry = TimeSpan.FromDays(7);
    options.ErrorExpiry = TimeSpan.FromDays(90);
});

app.MapNamedSubmissionEndpoints("register", "register-submissions").RequireAuthorization();
app.MapNamedSubmissionEndpoints("vetcheck", "vetcheck-submissions").RequireAuthorization();
```

The transfer classes above are host implementations of `ISubmissionTransfer`; their constructor dependencies are
resolved through DI. Collection names are derived automatically as `{name}-submissions`: `register-submissions`
and `vetcheck-submissions` in this example. Named installations ignore `CollectionName` overrides. Use distinct
installation names and route prefixes. Endpoint names are
prefixed with the installation name, so both groups can be exposed together without OpenAPI name collisions.

A named installation uses the shared `IMongoDatabase` by default. To use a different database, register an
`IMongoDatabase` keyed by the installation name before resolving the SDK services. Custom transfers can likewise be registered under that key before calling `AddNamedSubmissions`. Repositories
and MongoDB documents are internal implementation details.

Outside HTTP endpoints, resolve the installation's service from a scope using
`scope.ServiceProvider.GetRequiredKeyedService<ISubmissionService>("register")`. Its options are available through
`IOptionsMonitor<SubmissionOptions>.Get("register")`. Named routes resolve only their corresponding service, so
start/resume, list, animal updates, deletes, transfer, and retention cleanup stay within that installation.

### Endpoints

All take the CPH as `{county}/{parish}/{holding}` route segments.

| Method | Route | Does |
|---|---|---|
| GET | `/submission/{cph}` | Lists the user's submissions on the CPH, newest first |
| GET | `/submission/{cph}/start` | Resumes the user's draft on the CPH, creating one if they have none; `?key={submissionId}` resumes that draft |
| GET | `/submission/{cph}/draft` | Returns the user's open draft on the CPH, with its animals; 404 if they have none, and it never creates one |
| POST | `/submission/{cph}/draft` | Deletes every draft the user has on the CPH and returns a new empty one (no request body); sent submissions, other users' drafts and other CPHs are untouched |
| GET | `/submission/{cph}/{submissionId}` | Returns a submission, its properties and its animals |
| DELETE | `/submission/{cph}/{submissionId}` | Permanently deletes a submission in any status, with its properties and animals |
| POST, PATCH | `/submission/{cph}/{submissionId}/properties` | Replaces the draft's properties |
| GET | `/submission/{cph}/{submissionId}/{animalId}` | Returns an animal's status and data |
| POST, PATCH | `/submission/{cph}/{submissionId}/{animalId}` | Replaces an animal's status and data, adding it if new |
| DELETE | `/submission/{cph}/{submissionId}/{animalId}` | Removes an animal from a draft |
| POST | `/submission/{cph}/{submissionId}` | Transfers the draft and saves submitted status and timestamp |

Every route with a submission id, and start with a key, returns 404 when the submission belongs to another user,
whatever its status.

### Example URLs

With the named installations above hosted at `https://localhost:5001`, CPH `12/345/6789`, submission id
`ABC-DEF-GHJ`, and animal id `UK123123123`:

| Action | Method | Example URL |
|---|---|---|
| Start or resume the latest register draft | GET | `https://localhost:5001/register-submissions/12/345/6789/start` |
| Resume a specific register draft | GET | `https://localhost:5001/register-submissions/12/345/6789/start?key=ABC-DEF-GHJ` |
| Get the user's register draft, 404 if none | GET | `https://localhost:5001/register-submissions/12/345/6789/draft` |
| Replace the user's register draft with a new empty one | POST | `https://localhost:5001/register-submissions/12/345/6789/draft` |
| List register submissions | GET | `https://localhost:5001/register-submissions/12/345/6789` |
| Get a register submission | GET | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ` |
| Delete a register submission | DELETE | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ` |
| Replace a register draft's properties | POST or PATCH | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ/properties` |
| Get an animal | GET | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ/UK123123123` |
| Add or replace an animal's data | POST or PATCH | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ/UK123123123` |
| Delete an animal from a draft | DELETE | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ/UK123123123` |
| Submit the register draft | POST | `https://localhost:5001/register-submissions/12/345/6789/ABC-DEF-GHJ` |
| Start or resume the latest vetcheck draft | GET | `https://localhost:5001/vetcheck-submissions/12/345/6789/start` |
| Resume a specific vetcheck draft | GET | `https://localhost:5001/vetcheck-submissions/12/345/6789/start?key=PRS-PJY-WV8` |
| List vetcheck submissions | GET | `https://localhost:5001/vetcheck-submissions/12/345/6789` |

Use the submission id returned by that installation's start response in subsequent requests. A register submission
id cannot be used to resume or access a vetcheck submission. Omitting `key` resumes the user's draft for that CPH,
creating one only when none exists. Successful transfer confirms receipt and retains the local submission with `SUBMITTED` status and `SubmittedDate`.

`start` and the list are unchanged and still exist. `draft` is a literal route segment, so `GET` and `POST` on `draft`
are never treated as a submission id. In code, call `ISubmissionService.GetDraftAsync` and `ReplaceDraftAsync`.

For the default installation mapped with `app.MapSubmissionEndpoints()`, the equivalent start URL is
`https://localhost:5001/submission/12/345/6789/start`. Replace the example host and port with your service's address.

### Submission properties

Properties are data items that belong to the submission as a whole rather than to any one animal, such as a movement
date or a reference the host's journey collects once. They use the same `DataItem` key, value and type as animal data,
and are checked the same way: keys are required and must be unique ignoring case (`dob` and `DOB` clash), types must
be one of those listed under [Reading data items](#reading-data-items), and invalid items return 400.

Save them with a POST or PATCH to `/submission/{cph}/{submissionId}/properties`. Both replace the full set, so omitted
properties are removed and an empty array removes them all:

```json
{
  "properties": [
    { "key": "movementDate", "value": "2026-11-02", "type": "DATEONLY" },
    { "key": "reference", "value": "R1", "type": "STRING" }
  ]
}
```

Only drafts can change: a submitted draft returns 409, as for animals. Saving properties does not change the animals.
`SubmissionResponse.Properties` returns them, and `SubmissionTransferRequest.Properties` sends them downstream. A
submission saved before properties existed has none. In code, call `ISubmissionService.UpsertPropertiesAsync` with a
`SubmissionPropertiesRequest`.

Because `properties` is a fixed route segment, POST and PATCH can't save an animal whose id is `properties`.

### Exceptions the host maps

The service throws these, so the host's exception handler must map them to problem details:

| Exception | Status |
|---|---|
| `Defra.Livestock.Sdk.Core.Exceptions.NotFoundException` | 404 |
| `Defra.Livestock.Sdk.Submissions.Exceptions.SubmissionConflictException` | 409 |
| `ArgumentException` (including `SubmissionEmptyException` and the validation exceptions), `BadHttpRequestException` | 400 |
| `Defra.Livestock.Sdk.Core.Exceptions.ServiceUnavailableException` | 503 |

An empty user key is a host fault: `InvalidOperationException` from the endpoints (500).

### Transferring a submission

Implement `ISubmissionTransfer` to send a submitted draft downstream. Register it with the default installation, or
pass it to `AddNamedSubmissions` for each named installation as described above. Throw `ServiceUnavailableException`
when the downstream service cannot take it: the submission stays a draft and the caller can try again.
`NotConfiguredSubmissionTransfer` always does this, and stands in until a host's transfer is built.

Transfer implementations receive a `SubmissionTransferRequest` POCO containing the public `SubmissionId`, `Cph`,
`CreatedDate`, the submission's `Properties`, and all `Animals` with their status and full `DataItem` values. MongoDB document types, internal ids,
and optimistic concurrency versions are not exposed. Mapping creates a separate object graph so a transfer cannot
mutate stored submissions through its request.

When upgrading from the document-based transfer API, change `TransferAsync(SubmissionDocument, ...)` to
`TransferAsync(SubmissionTransferRequest, ...)` and use `SubmissionId` instead of `HashId`. Custom repository
implementations are no longer a public extension point; configure MongoDB through the database and installation options.

### Reading data items

`TryGetDataItem` finds a data item by key in any `DataItem[]`, such as an animal's `Data` or the submission's
`Properties` in a transfer request:

```csharp
using Defra.Livestock.Sdk.Submissions.Models;

if (animal.Data.TryGetDataItem("breed", out var breed))
{
    // use breed.Value and breed.Type
}
```

`GetDataItemValue` returns the value directly, as stored, or as the item's `Type`:

```csharp
string? raw   = animal.Data.GetDataItemValue("breed");
DateOnly dob  = animal.Data.GetDataItemValue<DateOnly>("dob");
DateTime seen = animal.Data.GetDataItemValue<DateTime>("lastSeen");
int? count    = animal.Data.GetDataItemValue<int?>("count");
DateOnly moved = submission.Properties.GetDataItemValue<DateOnly>("movementDate");
```

| `Type` | Read as | Format |
|---|---|---|
| `STRING` | `string` | as stored |
| `DATEONLY` | `DateOnly` | `yyyy-MM-dd` |
| `DATETIME` | `DateTime` (UTC) | ISO 8601, e.g. `2026-11-01T09:30:00Z`; no offset is taken as UTC |
| `INT` | `int` | invariant culture |
| `NUMBER` | `decimal` | invariant culture, e.g. `42.5` |
| `BOOL` | `bool` | `true` or `false`, any case |

A missing key throws `DataItemNotFoundException`. Asking for a type that doesn't match the item's `Type` throws
`DataItemTypeMismatchException`, a value that can't be parsed throws `InvalidDataItemValueException`, and an item whose
`Type` isn't one of the above throws `UnsupportedDataItemTypeException`. A null value returns null; ask for the nullable
form of a value type, such as `int?`, to read one, as `int` throws instead.

For an optional item, pass `throwIfNotFound: false` to get the default instead of an exception when the key is missing:

```csharp
string? colour = animal.Data.GetDataItemValue("colour", throwIfNotFound: false);     // null if missing
int? weight    = animal.Data.GetDataItemValue<int?>("weight", throwIfNotFound: false); // null if missing
```

Use the nullable form here too: `GetDataItemValue<int>` returns `0` for a missing key, which can't be told apart from a
stored zero.

Keys are compared case-insensitively. A null, empty or white-space key throws `DataItemKeyRequiredException`, and
more than one item with the key throws `InvalidOperationException`. Saving rejects keys that differ only by case, so
items saved through the service never hit this.

### Cleanup

`AddSubmissions()` registers a background service that cleans up at startup and hourly thereafter:

| Status | Retention option | Default | Age measured from |
|---|---|---|---|
| Draft | `DraftExpiry` | 30 days | `CreatedDate` |
| Submitted | `SubmittedExpiry` | 30 days | `SubmittedDate` |
| Error | `ErrorExpiry` | 30 days | `CreatedDate` |

All dates use UTC. Configured windows must be positive. Failed cleanup passes are logged and retried hourly.
Submitted records without a submission timestamp are retained rather than guessing their age.

```csharp
services.AddSubmissions(options =>
{
    options.DraftExpiry = TimeSpan.FromDays(30);
    options.SubmittedExpiry = TimeSpan.FromDays(30);
    options.ErrorExpiry = TimeSpan.FromDays(30);
});
```

The same options can be configured independently for each `AddNamedSubmissions` installation.
Successful completion of `ISubmissionTransfer.TransferAsync` confirms downstream receipt. The service saves
`SUBMITTED` status and the current UTC `SubmittedDate`, retaining the record for inspection until cleanup runs
at or after its submitted retention window. Submitted records remain readable but cannot be edited or resumed; they
can still be deleted with `DELETE /submission/{cph}/{submissionId}`.
A failed or pending transfer does not mark a draft as submitted. Error submissions follow their configured creation-age retention window.

### Stored documents

Submission ids are `Guid.CreateDisplayHash()` from `Defra.Livestock.Sdk.Core` (`XXX-XXX-XXX`). Callers may send them
in lower case or with `O`, `I` or `L` for `0` and `1`; the service reads those as the stored id.

The package registers camel-case element names for its own document types, so documents look the same whatever
conventions the host registers. The repository creates these indexes on first use:

| Index | Purpose |
|---|---|
| `unique_hashId` | Ids are unique; a clash is retried with a new GUID |
| `cph_createdDate` | Lists a CPH's submissions, newest first |
| `unique_draft_per_cph_userKey` | One draft per user per CPH: unique on cph and userKey for drafts that have a user key |

A user has at most one draft per CPH. Documents carry the user's key in `userKey`. A start without a key resumes the
user's draft, creating one only when they have none. Drafts and submitted submissions stored by earlier versions have
no `userKey`: they are never resumed or listed, cannot be reached by id (404), and are removed by the cleanup. Supplying
`?key={submissionId}` resumes that draft and preserves its properties, animals and data. An unknown key or a draft from another
CPH or another user returns 404; a submitted key returns 409. On first use, the repository removes the
legacy `unique_draft_per_cph` index if it exists. The database user needs permission to drop that index.

Saves check the document's `version`, so a change made by another request since the draft was read returns 409.
Deleting a submission removes its document from the collection, whatever its status. A submission that is unknown or
belongs to another CPH or another user returns 404. The delete checks `version` too, so it returns 409 if another request changed
the submission since it was read. In code, call `ISubmissionService.DeleteSubmissionAsync`.

### Upgrading from 0.6

- Additive: no existing endpoint, signature or behaviour changes, so there is no HTTP change.
- `ISubmissionService` gains `GetDraftAsync` and `ReplaceDraftAsync`. Anything that implements it, such as test fakes or
  decorators, must add the two methods.

### Upgrading from 0.5

- Register an `ISubmissionUserKeyProvider`; start-up fails without one.
- Every `ISubmissionService` method takes the user key after the CPH.
- Start and list return only the caller's submissions.
- Submissions stored before the upgrade have no user key and are unreachable; the cleanup removes them.

## Prerequisites

- .NET 10 SDK with C# 14 support. SDK selection and the Microsoft Testing Platform runner are configured in
  [global.json](global.json).
- To try a change in a consuming service: a local clone of [lis-dev](https://github.com/DEFRA/lis-dev), which runs a
  local NuGet server

## Setup

```bash
dotnet restore Submissions.slnx
dotnet build Submissions.slnx
```

## Running in development

This is a library, so it has no service of its own. To try a change in a consuming service before publishing, pack it
and push it to the local NuGet server that lis-dev runs on port 5555:

```bash
dotnet pack src/Submissions/Submissions.csproj -c Release -o ./artifacts /p:Version=0.0.0-local.1
dotnet nuget push "./artifacts/*.nupkg" --source http://localhost:5555/v3/index.json --api-key LOCAL-NUGET-API-KEY
```

Then reference that version from the consuming service.

## Running tests

Tests use xUnit v3 with Shouldly assertions and Microsoft Testing Platform. The endpoint tests run the endpoints in a
minimal host with an in-memory repository that round-trips documents through BSON, so they cover serialisation but not
MongoDB itself.

```bash
dotnet test --solution Submissions.slnx
```

## Pipelines

GitHub Actions use the composite actions under `actions/` in `DEFRA/lis-github-actions`. Every workflow pins these actions to the `v0.11.0` release commit (`5f5557f64c1344efb6ed44e482452f9cfe6bea51`). Update all `uses:` references together when moving to a newer release.

| Workflow | Trigger | Configured behaviour |
|---|---|---|
| [Prerelease](https://github.com/DEFRA/lis-sdk-nuget-submissions/blob/main/.github/workflows/prerelease.yml) | Push to `feature/**` or `hotfix/**` | Calculate a prerelease version, validate and run Sonar analysis, then tag the commit when validation succeeds and the quality gate passes |
| [Pull Request Validation](https://github.com/DEFRA/lis-sdk-nuget-submissions/blob/main/.github/workflows/pull-request.yml) | Pull request opened, updated or reopened against `main` | Calculate a prospective version, validate and run Sonar analysis; aggregate the job results into a required check |
| [Release](https://github.com/DEFRA/lis-sdk-nuget-submissions/blob/main/.github/workflows/release.yml) | Pull request merged into `main` | Calculate a stable version, validate and run Sonar analysis, then tag the merged commit when validation succeeds and the quality gate passes |
| [Publish](https://github.com/DEFRA/lis-sdk-nuget-submissions/blob/main/.github/workflows/publish.yml) | Push of a tag matching `*.*.*` | Run the central composite NuGet publishing action in a local job |

NuGet's trusted publishing policy must use repository owner `DEFRA`, repository `lis-sdk-nuget-submissions`, workflow filename `publish.yml`, and environment `release`. The `NUGET_USERNAME` secret identifies the policy creator. The publishing job stays in this repository because NuGet rejects authentication inside a reusable workflow hosted in another repository.

Publishing requires an artifact built from the tagged commit by a successful prerelease or release workflow. The artifact records its commit, version, workflow run and attempt; publishing waits for that attempt to finish successfully before authenticating with NuGet.

Dependabot branches receive patch versions. Their PR validation versions use the label `dependabot-alpha.<run>.<attempt>`; feature and hotfix prereleases require an LREG ticket.

## Branching policy

The repo uses mainline development. Branch from `main` and name the branch:

- `feature/LREG-<ticket>-<short-kebab-description>`
- `hotfix/LREG-<ticket>-<short-kebab-description>`

`LREG` must be uppercase, because the GitHub ruleset rejects other branch names. Rebase onto `main`
rather than merging `main` in.

## Contributing to this project

- Follow the [Defra software development standards](https://github.com/DEFRA/software-development-standards).
- Code style is configured in `.editorconfig` and `stylecop.json`, with StyleCop and .NET analyzers enabled during builds. Warnings are treated as errors. Run `dotnet format Submissions.slnx --verify-no-changes` to check formatting locally.
- Open a pull request against `main`. CI must pass and the Sonar quality gate must be green before merge.

## Licence

THIS INFORMATION IS LICENSED UNDER THE CONDITIONS OF THE OPEN GOVERNMENT LICENCE found at:

<http://www.nationalarchives.gov.uk/doc/open-government-licence/version/3>

The following attribution statement MUST be cited in your products and applications when using this information.

> Contains public sector information licensed under the Open Government licence v3

### About the licence

The Open Government Licence (OGL) was developed by the Controller of His Majesty's Stationery Office (HMSO) to enable information providers in the public sector to license the use and re-use of their information under a common open licence.

It is designed to encourage use and re-use of information freely and flexibly, with only a few conditions.

## Maintaining code analysis and public APIs

The build runs the .NET 10 recommended analyzer rules, StyleCop and SonarAnalyzer. Tests also receive xUnit analyzers through `xunit.v3`. Analyzer warnings are treated as errors; CA1707 is disabled for test code to allow descriptive names with underscores.

The library uses `Microsoft.CodeAnalysis.PublicApiAnalyzers` to track its public surface, including nullability and default parameter values. These files make API changes visible during review and help catch accidental changes to the contract used by consuming services.

Every merged PR to `main` enters the release pipeline, so there is no separate release preparation step. Update `src/Submissions/PublicAPI.Shipped.txt` in the same PR as the API change: it records the API contract that will be released on merge. Include both new types and their public members; for example, a new exception needs entries for both the type and its public constructor. The RS0016 code fix can generate declarations in `src/Submissions/PublicAPI.Unshipped.txt`; move those additions into the shipped file before merging.

Keep `PublicAPI.Unshipped.txt` empty apart from `#nullable enable` unless it contains intentional `*REMOVED*` entries. Retain `#nullable enable` at the top of both files. Preserve previously shipped declarations as the compatibility record, and represent intentional removals using `*REMOVED*` entries in the unshipped file. Review breaking changes explicitly, since consuming services can still depend on earlier package versions.
