// <copyright file="SubmissionEndpointsTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Endpoints;

using System.Net;
using System.Text;
using System.Text.Json;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Core.Extensions;
using Defra.Livestock.Sdk.Submissions.Models;
using Defra.Livestock.Sdk.Submissions.Tests.Support;

/// <summary>
/// Runs the submission endpoints through a minimal host. Host-specific concerns, such as authorization and correlation
/// ids, are covered by each host's own tests.
/// </summary>
public sealed class SubmissionEndpointsTests : IAsyncLifetime
{
    private const string Cph = "12/345/6789";
    private const string StartUrl = "/submission/12/345/6789/start";
    private const string DraftUrl = "/submission/12/345/6789/draft";
    private const string ListUrl = "/submission/12/345/6789";
    private const string Animal = "UK123123123";
    private const string UserA = SubmissionTestHost.DefaultUserKey;
    private const string UserB = "user-b";
    private const string DateOfBirth = """[{"key":"dob","value":"2026-11-01","type":"DATEONLY"}]""";
    private const string MovementDate = """[{"key":"movementDate","value":"2026-11-02","type":"dateonly"}]""";

    private SubmissionTestHost host = null!;

    private HttpClient Client => host.Client;

    /// <inheritdoc/>
    public async ValueTask InitializeAsync()
    {
        host = await SubmissionTestHost.StartAsync();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await host.DisposeAsync();
    }

    /// <summary>
    /// Verifies: Start should create a draft with no animals.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task StartShouldCreateADraftWithNoAnimals()
    {
        using var body = await GetJsonAsync(StartUrl);

        body.RootElement.GetProperty("submission-id").GetString().ShouldNotBeNullOrWhiteSpace();
        body.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(0);
        body.RootElement.GetProperty("properties").GetArrayLength().ShouldBe(0);
        body.RootElement.TryGetProperty("submitted-date", out _).ShouldBeFalse();
    }

    /// <summary>
    /// Verifies: Start should use the core display hash of the guid as the id.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task StartShouldUseTheCoreDisplayHashOfTheGuidAsTheId()
    {
        var id = await StartAsync();

        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.HashId.ShouldBe(id);
        stored.HashId.ShouldBe(Guid.Parse(stored.Id).CreateDisplayHash());
    }

    /// <summary>A subsequent start reuses the draft created by the first call.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithoutKeyShouldReuseExistingDraft()
    {
        var first = await StartAsync();

        (await StartAsync()).ShouldBe(first);
        host.Repository.Stored.ShouldHaveSingleItem();
    }

    /// <summary>A newer submitted document or another holding's draft is not resumed.</summary>
    /// <param name="status">The newer submission's status.</param>
    /// <param name="cph">The newer submission's holding.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData(SubmissionStatus.Submitted, Cph)]
    [InlineData(SubmissionStatus.Draft, "98/765/4321")]
    public async Task StartWithoutKeyShouldIgnoreIneligibleSubmissions(string status, string cph)
    {
        var first = await StartAsync();
        await host.Repository.TryInsertDraftAsync(
            new SubmissionDocument
            {
                Id = Guid.NewGuid().ToString(),
                HashId = "ABC-DEF-GHJ",
                Cph = cph,
                CreatedDate = DateTime.UtcNow.AddMinutes(1),
                Status = status,
                UserKey = UserA,
            },
            TestContext.Current.CancellationToken);

        (await StartAsync()).ShouldBe(first);
        host.Repository.Stored.Count.ShouldBe(2);
    }

    /// <summary>A submitted document does not prevent creating a draft when no draft exists.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithoutKeyShouldCreateDraftWhenOnlySubmittedDocumentsExist()
    {
        await host.Repository.TryInsertDraftAsync(
            new SubmissionDocument
            {
                Id = Guid.NewGuid().ToString(),
                HashId = "ABC-DEF-GHJ",
                Cph = Cph,
                CreatedDate = DateTime.UtcNow,
                Status = SubmissionStatus.Submitted,
                UserKey = UserA,
            },
            TestContext.Current.CancellationToken);

        var id = await StartAsync();

        id.ShouldNotBe("ABC-DEF-GHJ");
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(submission => submission.HashId == id && submission.Status == SubmissionStatus.Draft);
    }

    /// <summary>A key resumes the selected draft, preserving its animals even when another draft exists.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithKeyShouldResumeSelectedDraft()
    {
        var first = await StartAsync();
        using var saved = await PostAsync($"{ListUrl}/{first}/{Animal}", AnimalJson("complete", DateOfBirth));
        saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        var second = "ABC-DEF-GHJ";
        await host.Repository.TryInsertDraftAsync(
            new SubmissionDocument
            {
                Id = Guid.NewGuid().ToString(),
                HashId = second,
                Cph = Cph,
                CreatedDate = DateTime.UtcNow.AddMinutes(1),
                Status = SubmissionStatus.Draft,
                UserKey = UserB,
            },
            TestContext.Current.CancellationToken);

        using var resumed = await GetJsonAsync($"{StartUrl}?key={first.ToLowerInvariant()}");

        resumed.RootElement.GetProperty("submission-id").GetString().ShouldBe(first);
        resumed.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(1);
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(submission => submission.HashId == second && submission.Animals.Count == 0);
    }

    /// <summary>Unknown or empty keys do not silently create drafts.</summary>
    /// <param name="key">The supplied key.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData("missing")]
    [InlineData("")]
    public async Task StartWithUnknownKeyShouldReturn404(string key)
    {
        using var response = await Client.GetAsync($"{StartUrl}?key={key}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldBeEmpty();
    }

    /// <summary>A key cannot resume another holding's submission.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithAnotherCphKeyShouldReturn404()
    {
        var id = await StartAsync();

        using var response = await Client.GetAsync($"/submission/98/765/4321/start?key={id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.Count.ShouldBe(1);
    }

    /// <summary>A submitted draft cannot be resumed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithSubmittedKeyShouldReturn409()
    {
        var id = await StartAsync();
        var submission = host.Repository.Stored.ShouldHaveSingleItem();
        submission.Status = SubmissionStatus.Submitted;
        await host.Repository.TryInsertDraftAsync(submission, TestContext.Current.CancellationToken);

        using var response = await Client.GetAsync($"{StartUrl}?key={id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        host.Repository.Stored.ShouldHaveSingleItem().Status.ShouldBe(SubmissionStatus.Submitted);
    }

    /// <summary>
    /// Verifies: Start should try again when the hash id clashes.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task StartShouldTryAgainWhenTheHashIdClashes()
    {
        host.Repository.HashIdClashes = 2;

        var id = await StartAsync();

        host.Repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe(id);
    }

    /// <summary>
    /// Verifies: Start should return 409 when the hash id keeps clashing.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task StartShouldReturn409WhenTheHashIdKeepsClashing()
    {
        host.Repository.HashIdClashes = 3;

        using var response = await Client.GetAsync(StartUrl, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>
    /// Verifies: Start should return 400 for an invalid cph.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task StartShouldReturn400ForAnInvalidCph()
    {
        using var response = await Client.GetAsync("/submission/1/345/6789/start", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies: An animal should be saved read back and deleted.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task AnAnimalShouldBeSavedReadBackAndDeleted()
    {
        var id = await StartAsync();

        using (var saved = await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth)))
        {
            saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var animal = await GetJsonAsync($"{ListUrl}/{id}/{Animal}"))
        {
            animal.RootElement.GetProperty("animal-id").GetString().ShouldBe(Animal);
            animal.RootElement.GetProperty("status").GetString().ShouldBe("complete");
            var item = animal.RootElement.GetProperty("data").EnumerateArray().ShouldHaveSingleItem();
            item.GetProperty("value").GetString().ShouldBe("2026-11-01");
        }

        using (var deleted = await Client.DeleteAsync($"{ListUrl}/{id}/{Animal}", TestContext.Current.CancellationToken))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        host.Repository.Stored.ShouldHaveSingleItem().Animals.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: PATCH should replace an animal's complete status and data, like POST.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task PatchShouldReplaceAnAnimal()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("draft", DateOfBirth))).Dispose();

        using (var content = new StringContent(AnimalJson("complete", MovementDate), Encoding.UTF8, "application/json"))
        using (var patched = await Client.PatchAsync($"{ListUrl}/{id}/{Animal}", content, TestContext.Current.CancellationToken))
        {
            patched.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var animal = await GetJsonAsync($"{ListUrl}/{id}/{Animal}");
        animal.RootElement.GetProperty("status").GetString().ShouldBe("complete");
        var item = animal.RootElement.GetProperty("data").EnumerateArray().ShouldHaveSingleItem();
        item.GetProperty("key").GetString().ShouldBe("movementDate");
    }

    /// <summary>
    /// Verifies: A submission should be deleted from the store.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task ASubmissionShouldBeDeleted()
    {
        var id = await StartAsync();

        using (var deleted = await Client.DeleteAsync($"{ListUrl}/{id}", TestContext.Current.CancellationToken))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        host.Repository.Stored.ShouldBeEmpty();
        using var response = await Client.GetAsync($"{ListUrl}/{id}", TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies: A submitted submission should also be deleted.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task ASubmittedSubmissionShouldBeDeleted()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        using (var submitted = await PostAsync($"{ListUrl}/{id}"))
        {
            submitted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var deleted = await Client.DeleteAsync($"{ListUrl}/{id}", TestContext.Current.CancellationToken))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        host.Repository.Stored.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Deleting a submission for another cph should return 404 and keep it.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task DeletingASubmissionForAnotherCphShouldReturn404()
    {
        var id = await StartAsync();

        using var response = await Client.DeleteAsync($"/submission/98/765/4321/{id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldHaveSingleItem();
    }

    /// <summary>
    /// Verifies: Deleting a submission should return 409 when it changed meanwhile.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task DeletingASubmissionShouldReturn409WhenItChangedMeanwhile()
    {
        var id = await StartAsync();
        host.Repository.RejectNextDelete = true;

        using var response = await Client.DeleteAsync($"{ListUrl}/{id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        host.Repository.Stored.ShouldHaveSingleItem();
    }

    /// <summary>
    /// Verifies: Endpoints should accept the id in lower case.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task EndpointsShouldAcceptTheIdInLowerCase()
    {
        var id = await StartAsync();

        using var response = await Client.GetAsync($"{ListUrl}/{id.ToLowerInvariant()}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>
    /// Verifies: A submission for another cph should not be found.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task ASubmissionForAnotherCphShouldNotBeFound()
    {
        var id = await StartAsync();

        using var response = await Client.GetAsync($"/submission/98/765/4321/{id}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies: Saving should return 400 for an unsupported type.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingShouldReturn400ForAnUnsupportedType()
    {
        var id = await StartAsync();

        using var response = await PostAsync(
            $"{ListUrl}/{id}/{Animal}",
            AnimalJson("draft", """[{"key":"dob","value":"x","type":"COLOUR"}]"""));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies: Saving should return 400 when two data items share a key, and store nothing.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingShouldReturn400ForDuplicateDataItemKeys()
    {
        var id = await StartAsync();

        using var response = await PostAsync(
            $"{ListUrl}/{id}/{Animal}",
            AnimalJson("draft", """[{"key":"dob","value":"2020-01-01","type":"DATEONLY"},{"key":"dob","value":"2021-01-01","type":"DATEONLY"}]"""));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var animal = await Client.GetAsync($"{ListUrl}/{id}/{Animal}", TestContext.Current.CancellationToken);
        animal.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies: Saving an animal rejects keys that differ only by case, matching key lookups, and stores nothing.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingShouldReturn400ForKeysThatDifferOnlyByCase()
    {
        var id = await StartAsync();

        using var response = await PostAsync(
            $"{ListUrl}/{id}/{Animal}",
            AnimalJson("draft", """[{"key":"dob","value":"2020-01-01","type":"DATEONLY"},{"key":"DOB","value":"2021-01-01","type":"DATEONLY"}]"""));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        host.Repository.Stored.ShouldHaveSingleItem().Animals.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Saving properties rejects keys that differ only by case, and stores nothing.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingPropertiesShouldReturn400ForKeysThatDifferOnlyByCase()
    {
        var id = await StartAsync();

        using var response = await PostAsync(
            $"{ListUrl}/{id}/properties",
            PropertiesJson("""[{"key":"movementDate","value":"2026-11-02","type":"DATEONLY"},{"key":"MovementDate","value":"2026-11-03","type":"DATEONLY"}]"""));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        host.Repository.Stored.ShouldHaveSingleItem().Properties.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Saving should return 409 when the draft changed meanwhile.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingShouldReturn409WhenTheDraftChangedMeanwhile()
    {
        var id = await StartAsync();
        host.Repository.RejectNextReplace = true;

        using var response = await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("draft", DateOfBirth));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>
    /// Verifies: Properties should be saved, returned with the submission and sent with the transfer.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task PropertiesShouldBeSavedReturnedAndTransferred()
    {
        var id = await StartAsync();

        using (var saved = await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson(MovementDate)))
        {
            saved.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var body = await GetJsonAsync($"{ListUrl}/{id}"))
        {
            var property = body.RootElement.GetProperty("properties").EnumerateArray().ShouldHaveSingleItem();
            property.GetProperty("key").GetString().ShouldBe("movementDate");
            property.GetProperty("value").GetString().ShouldBe("2026-11-02");
            property.GetProperty("type").GetString().ShouldBe(PropertyTypes.DateOnly);
            body.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(0);
        }

        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        using (var submitted = await PostAsync($"{ListUrl}/{id}"))
        {
            submitted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var transferred = host.Transfer.Transferred.ShouldHaveSingleItem();
        transferred.Properties.GetDataItemValue<DateOnly>("movementDate").ShouldBe(new DateOnly(2026, 11, 2));
        transferred.Animals.ShouldHaveSingleItem().AnimalId.ShouldBe(Animal);
    }

    /// <summary>
    /// Verifies: Both POST and PATCH replace the full set of properties and leave the animals alone.
    /// </summary>
    /// <param name="method">The HTTP method of the second save.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Theory]
    [InlineData("POST")]
    [InlineData("PATCH")]
    public async Task SavingPropertiesShouldReplaceThemAndKeepTheAnimals(string method)
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        (await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson(MovementDate))).Dispose();

        using var content = new StringContent(
            PropertiesJson("""[{"key":"reference","value":"R1","type":"STRING"}]"""),
            Encoding.UTF8,
            "application/json");
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{ListUrl}/{id}/properties") { Content = content };
        using var response = await Client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.Properties.ShouldHaveSingleItem().Key.ShouldBe("reference");
        stored.Animals.ShouldHaveSingleItem().AnimalId.ShouldBe(Animal);
    }

    /// <summary>
    /// Verifies: An empty array removes all properties.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingAnEmptyPropertiesArrayShouldRemoveThem()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson(MovementDate))).Dispose();

        using var response = await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson("[]"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        host.Repository.Stored.ShouldHaveSingleItem().Properties.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Saving properties should return 400 for an invalid body and store nothing.
    /// </summary>
    /// <param name="json">The request body.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Theory]
    [InlineData("""{"properties":[{"key":"a","value":"x","type":"COLOUR"}]}""")]
    [InlineData("""{"properties":[{"key":"a","value":"1","type":"INT"},{"key":"a","value":"2","type":"INT"}]}""")]
    [InlineData("""{"properties":[{"key":" ","value":"1","type":"INT"}]}""")]
    [InlineData("""{"properties":[null]}""")]
    [InlineData("""{"properties":null}""")]
    [InlineData("""{}""")]
    [InlineData(null)]
    public async Task SavingPropertiesShouldReturn400ForAnInvalidBody(string? json)
    {
        var id = await StartAsync();

        using var response = await PostAsync($"{ListUrl}/{id}/properties", json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        host.Repository.Stored.ShouldHaveSingleItem().Properties.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Saving properties should return 404 for another CPH's submission and 409 once submitted.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingPropertiesShouldOnlyChangeTheCphsDrafts()
    {
        var id = await StartAsync();

        using (var otherCph = await PostAsync($"/submission/98/765/4321/{id}/properties", PropertiesJson(MovementDate)))
        {
            otherCph.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        (await PostAsync($"{ListUrl}/{id}")).Dispose();

        using var submitted = await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson(MovementDate));

        submitted.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        host.Repository.Stored.ShouldHaveSingleItem().Properties.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Saving properties should return 409 when the draft changed meanwhile.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingPropertiesShouldReturn409WhenTheDraftChangedMeanwhile()
    {
        var id = await StartAsync();
        host.Repository.RejectNextReplace = true;

        using var response = await PostAsync($"{ListUrl}/{id}/properties", PropertiesJson(MovementDate));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>
    /// Verifies: Saving an animal should return 400 when its data is null.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SavingShouldReturn400WhenTheDataIsNull()
    {
        var id = await StartAsync();

        using var response = await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("draft", "null"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies: Submit should retain the submission with submitted status and a timestamp.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SubmitShouldRetainTimestampedSubmissionAfterConfirmedTransfer()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();

        using (var submitted = await PostAsync($"{ListUrl}/{id}"))
        {
            submitted.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        host.Transfer.TransferredIds.ShouldBe([id]);
        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.Status.ShouldBe(SubmissionStatus.Submitted);
        stored.SubmittedDate.ShouldNotBeNull();
        using var body = await GetJsonAsync($"{ListUrl}/{id}");
        body.RootElement.GetProperty("status").GetString().ShouldBe(SubmissionStatus.Submitted);
        body.RootElement.GetProperty("submitted-date").GetDateTimeOffset().UtcDateTime.ShouldBe(stored.SubmittedDate.Value);
    }

    /// <summary>
    /// Verifies: A submitted draft should no longer change.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task ASubmittedDraftShouldNoLongerChange()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        (await PostAsync($"{ListUrl}/{id}")).Dispose();

        using var response = await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("draft", DateOfBirth));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>
    /// Verifies: Submit should return 400 when there are no animals.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SubmitShouldReturn400WhenThereAreNoAnimals()
    {
        var id = await StartAsync();

        using var response = await PostAsync($"{ListUrl}/{id}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        host.Transfer.TransferredIds.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Submit should leave a draft when the transfer is unavailable.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task SubmitShouldLeaveADraftWhenTheTransferIsUnavailable()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        host.Transfer.FailWith = new ServiceUnavailableException("Downstream is unavailable.");

        using var response = await PostAsync($"{ListUrl}/{id}");

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        host.Repository.Stored.ShouldHaveSingleItem().Status.ShouldBe(SubmissionStatus.Draft);
    }

    /// <summary>
    /// Verifies: List should return the cphs submissions.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task ListShouldReturnTheCphsSubmissions()
    {
        var id = await StartAsync();

        using var body = await GetJsonAsync(ListUrl);

        body.RootElement.GetProperty("submissions").EnumerateArray().ShouldHaveSingleItem()
            .GetProperty("submission-id").GetString().ShouldBe(id);
        host.Repository.Stored.ShouldHaveSingleItem().Cph.ShouldBe(Cph);
    }

    /// <summary>A new draft is stored with the key of the user who started it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartShouldStoreTheUsersKeyOnANewDraft()
    {
        var id = await StartAsync();

        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.HashId.ShouldBe(id);
        stored.UserKey.ShouldBe(UserA);
    }

    /// <summary>Two users on the same holding each get, and keep resuming, their own draft.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartShouldGiveEachUserTheirOwnDraftOnTheSameCph()
    {
        var first = await StartAsync();
        var second = await StartAsync(UserB);

        second.ShouldNotBe(first);
        (await StartAsync()).ShouldBe(first);
        (await StartAsync(UserB)).ShouldBe(second);
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(submission => submission.HashId == second && submission.UserKey == UserB);
    }

    /// <summary>A draft stored before per-user drafts belongs to no one and is never resumed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartShouldCreateANewDraftWhenOnlyAKeylessDraftExists()
    {
        await host.Repository.TryInsertDraftAsync(CreateDraft("ABC-DEF-GHJ", userKey: null), TestContext.Current.CancellationToken);

        var id = await StartAsync();

        id.ShouldNotBe("ABC-DEF-GHJ");
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(submission => submission.HashId == id && submission.UserKey == UserA);
    }

    /// <summary>A key cannot resume another user's draft on the same holding.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartWithAKeyShouldReturn404ForAnotherUsersDraft()
    {
        var id = await StartAsync();

        using var response = await SendAsync(HttpMethod.Get, $"{StartUrl}?key={id}", UserB);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldHaveSingleItem().UserKey.ShouldBe(UserA);
    }

    /// <summary>When the same user's concurrent start stores a draft first, start resumes it rather than failing.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartShouldResumeTheDraftAConcurrentRequestCreatedForTheSameUser()
    {
        host.Repository.DraftCreatedByAnotherRequest = CreateDraft("ABC-DEF-GHJ", UserA);

        (await StartAsync()).ShouldBe("ABC-DEF-GHJ");

        host.Repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe("ABC-DEF-GHJ");
    }

    /// <summary>The list holds only the requesting user's submissions on the holding.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task ListShouldReturnOnlyTheUsersSubmissions()
    {
        var id = await StartAsync();
        await StartAsync(UserB);
        await host.Repository.TryInsertDraftAsync(CreateDraft("ABC-DEF-GHJ", userKey: null), TestContext.Current.CancellationToken);

        using var body = await GetJsonAsync(ListUrl);

        body.RootElement.GetProperty("submissions").EnumerateArray().ShouldHaveSingleItem()
            .GetProperty("submission-id").GetString().ShouldBe(id);
    }

    /// <summary>Every call by id answers 404 to another user and leaves the owner's draft unchanged.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The path after the submission id.</param>
    /// <param name="body">The request body, if any.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData("GET", "", null)]
    [InlineData("DELETE", "", null)]
    [InlineData("POST", "", null)]
    [InlineData("GET", "/" + Animal, null)]
    [InlineData("POST", "/" + Animal, """{"status":"complete","data":[]}""")]
    [InlineData("PATCH", "/" + Animal, """{"status":"complete","data":[]}""")]
    [InlineData("DELETE", "/" + Animal, null)]
    [InlineData("POST", "/properties", """{"properties":[{"key":"movementDate","value":"2026-11-02","type":"dateonly"}]}""")]
    [InlineData("PATCH", "/properties", """{"properties":[{"key":"movementDate","value":"2026-11-02","type":"dateonly"}]}""")]
    public async Task CallsByIdShouldReturn404ForAnotherUsersSubmission(string method, string path, string? body)
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();

        using var response = await SendAsync(new HttpMethod(method), $"{ListUrl}/{id}{path}", UserB, body);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.Status.ShouldBe(SubmissionStatus.Draft);
        stored.Version.ShouldBe(1);
        stored.Animals.ShouldHaveSingleItem().Status.ShouldBe(ItemStatus.Complete);
        stored.Properties.ShouldBeEmpty();
        host.Transfer.TransferredIds.ShouldBeEmpty();
    }

    /// <summary>A sent submission stays the sender's: another user can neither read nor delete it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task ASubmittedSubmissionShouldReturn404ToAnotherUser()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).Dispose();
        (await PostAsync($"{ListUrl}/{id}")).Dispose();

        using var read = await SendAsync(HttpMethod.Get, $"{ListUrl}/{id}", UserB);
        using var deleted = await SendAsync(HttpMethod.Delete, $"{ListUrl}/{id}", UserB);

        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldHaveSingleItem().Status.ShouldBe(SubmissionStatus.Submitted);
        using var own = await GetJsonAsync($"{ListUrl}/{id}");
        own.RootElement.GetProperty("submission-id").GetString().ShouldBe(id);
    }

    /// <summary>A submission stored before per-user drafts cannot be reached by id.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The path after the holding.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData("GET", "/ABC-DEF-GHJ")]
    [InlineData("DELETE", "/ABC-DEF-GHJ")]
    [InlineData("POST", "/ABC-DEF-GHJ")]
    [InlineData("GET", "/start?key=ABC-DEF-GHJ")]
    public async Task CallsByIdShouldReturn404ForASubmissionStoredWithoutAUserKey(string method, string path)
    {
        var keyless = CreateDraft("ABC-DEF-GHJ", userKey: null);
        keyless.Animals.Add(new SubmissionAnimalDocument { AnimalId = Animal, Status = ItemStatus.Complete });
        await host.Repository.TryInsertDraftAsync(keyless, TestContext.Current.CancellationToken);

        using var response = await SendAsync(new HttpMethod(method), ListUrl + path, UserA);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldHaveSingleItem().Status.ShouldBe(SubmissionStatus.Draft);
        host.Transfer.TransferredIds.ShouldBeEmpty();
    }

    /// <summary>A provider that returns no key is a host fault, not a bad request.</summary>
    /// <param name="url">The endpoint called.</param>
    /// <param name="userKey">The key the provider returns.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData(StartUrl, null)]
    [InlineData(StartUrl, "   ")]
    [InlineData(ListUrl, null)]
    [InlineData(ListUrl + "/ABC-DEF-GHJ", null)]
    public async Task EndpointsShouldReturn500WhenTheProviderReturnsNoUserKey(string url, string? userKey)
    {
        using var response = await SendAsync(HttpMethod.Get, url, userKey);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        host.Repository.Stored.ShouldBeEmpty();
    }

    /// <summary>
    /// Verifies: Endpoints should use the route prefix given.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous test.</returns>
    [Fact]
    public async Task EndpointsShouldUseTheRoutePrefixGiven()
    {
        await using var prefixed = await SubmissionTestHost.StartAsync("/death-submission/");

        using var response = await prefixed.Client.GetAsync("/death-submission/12/345/6789/start", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>GET draft with no draft returns 404 and creates nothing.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task GetDraftShouldReturn404AndCreateNothingWhenThereIsNoDraft()
    {
        using var first = await Client.GetAsync(DraftUrl, TestContext.Current.CancellationToken);
        using var second = await Client.GetAsync(DraftUrl, TestContext.Current.CancellationToken);

        first.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        second.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldBeEmpty();
    }

    /// <summary>GET draft with an invalid CPH returns 400.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task DraftShouldReturn400ForAnInvalidCph()
    {
        using var get = await Client.GetAsync("/submission/1/345/6789/draft", TestContext.Current.CancellationToken);
        using var post = await PostAsync("/submission/1/345/6789/draft");

        get.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        post.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>POST draft with no draft returns an empty new draft, and GET then returns the same one.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldCreateAnEmptyDraftThatGetDraftReturns()
    {
        using var created = await PostJsonAsync(DraftUrl);
        using var read = await GetJsonAsync(DraftUrl);

        created.RootElement.GetProperty("submission-id").GetString().ShouldNotBeNullOrWhiteSpace();
        created.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(0);
        created.RootElement.GetProperty("status").GetString().ShouldBe("DRAFT");
        read.RootElement.GetProperty("submission-id").GetString().ShouldBe(created.RootElement.GetProperty("submission-id").GetString());
        read.RootElement.GetProperty("created-date").GetString().ShouldBe(created.RootElement.GetProperty("created-date").GetString());
        host.Repository.Stored.ShouldHaveSingleItem();
    }

    /// <summary>GET draft returns animals and does not create, change or delete anything.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task GetDraftShouldReturnTheExistingDraftWithItsAnimals()
    {
        var id = await StartAsync();
        (await PostAsync($"{ListUrl}/{id}/{Animal}", AnimalJson("complete", DateOfBirth))).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var body = await GetJsonAsync(DraftUrl);

        body.RootElement.GetProperty("submission-id").GetString().ShouldBe(id);
        body.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(1);
        host.Repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe(id);
    }

    /// <summary>POST draft deletes the old draft with its animals and returns a new empty one.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldReplaceAnExistingDraft()
    {
        var oldId = await StartAsync();
        (await PostAsync($"{ListUrl}/{oldId}/{Animal}", AnimalJson("complete", DateOfBirth))).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var created = await PostJsonAsync(DraftUrl);

        var newId = created.RootElement.GetProperty("submission-id").GetString()!;
        newId.ShouldNotBe(oldId);
        created.RootElement.GetProperty("animals").GetArrayLength().ShouldBe(0);
        using var oldRead = await Client.GetAsync($"{ListUrl}/{oldId}", TestContext.Current.CancellationToken);
        oldRead.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe(newId);
    }

    /// <summary>POST draft leaves the user's sent submission on the CPH alone.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldLeaveASentSubmissionAlone()
    {
        var sent = await StartAsync();
        (await PostAsync($"{ListUrl}/{sent}/{Animal}", AnimalJson("complete", DateOfBirth))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostAsync($"{ListUrl}/{sent}")).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var created = await PostJsonAsync(DraftUrl);

        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(s => s.HashId == sent && s.Status == SubmissionStatus.Submitted);
        host.Repository.Stored.ShouldContain(s => s.HashId == created.RootElement.GetProperty("submission-id").GetString() && s.Status == SubmissionStatus.Draft);
    }

    /// <summary>Two users on one CPH each have their own draft, and one user's POST does not delete the other's.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldLeaveAnotherUsersDraftAlone()
    {
        var other = await StartAsync(UserB);
        var mine = await StartAsync();

        using var created = await PostJsonAsync(DraftUrl);

        var newId = created.RootElement.GetProperty("submission-id").GetString();
        newId.ShouldNotBe(mine);
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(s => s.HashId == other && s.UserKey == UserB);
        using var otherDraft = await SendAsync(HttpMethod.Get, DraftUrl, UserB);
        otherDraft.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var otherBody = JsonDocument.Parse(await otherDraft.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        otherBody.RootElement.GetProperty("submission-id").GetString().ShouldBe(other);
    }

    /// <summary>POST draft leaves a draft on another CPH alone.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldLeaveADraftOnAnotherCphAlone()
    {
        using var otherCph = await GetJsonAsync("/submission/12/345/6790/start");

        using var created = await PostJsonAsync(DraftUrl);

        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(s => s.HashId == otherCph.RootElement.GetProperty("submission-id").GetString());
    }

    /// <summary>A draft with no user key is neither returned by GET draft nor deleted by POST draft.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task DraftShouldIgnoreAKeylessDraft()
    {
        await host.Repository.TryInsertDraftAsync(CreateDraft("ABC-DEF-GHJ", userKey: null), TestContext.Current.CancellationToken);

        using var get = await Client.GetAsync(DraftUrl, TestContext.Current.CancellationToken);
        using var created = await PostJsonAsync(DraftUrl);

        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        host.Repository.Stored.Count.ShouldBe(2);
        host.Repository.Stored.ShouldContain(s => s.HashId == "ABC-DEF-GHJ" && s.UserKey == null);
    }

    /// <summary>POST draft clears a draft a concurrent request created first, and tries again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldTryAgainWhenAConcurrentRequestGotInFirst()
    {
        host.Repository.DraftCreatedByAnotherRequest = CreateDraft("ABC-DEF-GHJ", UserA);

        using var created = await PostJsonAsync(DraftUrl);

        var stored = host.Repository.Stored.ShouldHaveSingleItem();
        stored.HashId.ShouldBe(created.RootElement.GetProperty("submission-id").GetString());
        stored.HashId.ShouldNotBe("ABC-DEF-GHJ");
    }

    /// <summary>POST draft returns 409 when it keeps failing to insert.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task PostDraftShouldReturn409WhenTheInsertKeepsFailing()
    {
        host.Repository.HashIdClashes = 3;

        using var response = await PostAsync(DraftUrl);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>GET and POST on the draft route reach the draft handlers, not get-submission or submit.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task DraftRoutesShouldBeMatchedBeforeTheSubmissionIdRoutes()
    {
        // The literal segment reaches the draft handlers: get-submission and submit would answer 404 for the id "draft".
        var id = await StartAsync();

        using var read = await GetJsonAsync(DraftUrl);
        using var replaced = await PostJsonAsync(DraftUrl);

        read.RootElement.GetProperty("submission-id").GetString().ShouldBe(id);
        replaced.RootElement.GetProperty("submission-id").GetString().ShouldNotBe(id);
        host.Transfer.TransferredIds.ShouldBeEmpty();
    }

    private static string AnimalJson(string status, string data) => $$"""{"status":"{{status}}","data":{{data}}}""";

    private static string PropertiesJson(string properties) => $$"""{"properties":{{properties}}}""";

    private static SubmissionDocument CreateDraft(string hashId, string? userKey) => new()
    {
        Id = Guid.NewGuid().ToString(),
        HashId = hashId,
        Cph = Cph,
        CreatedDate = DateTime.UtcNow,
        Status = SubmissionStatus.Draft,
        UserKey = userKey,
    };

    private async Task<string> StartAsync()
    {
        using var body = await GetJsonAsync(StartUrl);
        return body.RootElement.GetProperty("submission-id").GetString()!;
    }

    private async Task<string> StartAsync(string userKey)
    {
        using var response = await SendAsync(HttpMethod.Get, StartUrl, userKey);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("submission-id").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? userKey, string? json = null)
    {
        using var request = new HttpRequestMessage(method, url);

        // Set on the request, the header replaces the client's default user, and an empty one stands for no user.
        request.Headers.TryAddWithoutValidation(StubSubmissionUserKeyProvider.HeaderName, userKey ?? string.Empty);

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return await Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<JsonDocument> GetJsonAsync(string url)
    {
        using var response = await Client.GetAsync(url, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private async Task<JsonDocument> PostJsonAsync(string url)
    {
        using var response = await PostAsync(url);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private async Task<HttpResponseMessage> PostAsync(string url, string? json = null)
    {
        using var content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json");
        return await Client.PostAsync(url, content, TestContext.Current.CancellationToken);
    }
}
