// <copyright file="SubmissionServiceTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Services;

using Defra.Livestock.Sdk.Submissions.Exceptions;
using Defra.Livestock.Sdk.Submissions.Models;
using Defra.Livestock.Sdk.Submissions.Services;
using Defra.Livestock.Sdk.Submissions.Storage;
using Defra.Livestock.Sdk.Submissions.Tests.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

/// <summary>Verifies the service's handling of the user key it is given.</summary>
public sealed class SubmissionServiceTests
{
    private const string Cph = "12/345/6789";
    private const string SubmissionId = "ABC-DEF-GHJ";
    private const string Animal = "UK123";

    /// <summary>An empty user key is the host's fault, refused before storage is touched.</summary>
    /// <param name="userKey">The user key given.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EveryMethodShouldThrowArgumentExceptionForAnEmptyUserKey(string? userKey)
    {
        var repository = Substitute.For<ISubmissionRepository>();
        var service = new SubmissionService(
            repository,
            Substitute.For<ISubmissionTransfer>(),
            TimeProvider.System,
            NullLogger<SubmissionService>.Instance);
        var token = TestContext.Current.CancellationToken;
        var animal = new AnimalRequest { Status = ItemStatus.Complete, Data = [] };
        var properties = new SubmissionPropertiesRequest { Properties = [] };
        Func<Task>[] calls =
        [
            () => service.ListAsync(Cph, userKey!, token),
            () => service.StartAsync(Cph, userKey!, token),
            () => service.StartAsync(Cph, userKey!, SubmissionId, token),
            () => service.GetSubmissionAsync(Cph, userKey!, SubmissionId, token),
            () => service.DeleteSubmissionAsync(Cph, userKey!, SubmissionId, token),
            () => service.GetAnimalAsync(Cph, userKey!, SubmissionId, Animal, token),
            () => service.UpsertAnimalAsync(Cph, userKey!, SubmissionId, Animal, animal, token),
            () => service.UpsertPropertiesAsync(Cph, userKey!, SubmissionId, properties, token),
            () => service.DeleteAnimalAsync(Cph, userKey!, SubmissionId, Animal, token),
            () => service.SubmitAsync(Cph, userKey!, SubmissionId, token),
        ];

        foreach (var call in calls)
        {
            (await Should.ThrowAsync<ArgumentException>(call)).ParamName.ShouldBe("userKey");
        }

        repository.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>The draft methods refuse an empty user key before storage is touched.</summary>
    /// <param name="userKey">The user key given.</param>
    /// <returns>The asynchronous test.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task DraftMethodsShouldThrowArgumentExceptionForAnEmptyUserKey(string? userKey)
    {
        var repository = Substitute.For<ISubmissionRepository>();
        var service = new SubmissionService(
            repository,
            Substitute.For<ISubmissionTransfer>(),
            TimeProvider.System,
            NullLogger<SubmissionService>.Instance);
        var token = TestContext.Current.CancellationToken;

        (await Should.ThrowAsync<ArgumentException>(() => service.GetDraftAsync(Cph, userKey!, token))).ParamName.ShouldBe("userKey");
        (await Should.ThrowAsync<ArgumentException>(() => service.ReplaceDraftAsync(Cph, userKey!, token))).ParamName.ShouldBe("userKey");

        repository.ReceivedCalls().ShouldBeEmpty();
    }

    /// <summary>Getting the draft never creates one, and replacing it returns the same draft to the next get.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task GetDraftShouldThrowNotFoundWithoutCreatingAndFindWhatReplaceCreated()
    {
        var repository = new InMemorySubmissionRepository();
        var service = new SubmissionService(
            repository,
            new RecordingSubmissionTransfer(),
            TimeProvider.System,
            NullLogger<SubmissionService>.Instance);
        var token = TestContext.Current.CancellationToken;

        await Should.ThrowAsync<SubmissionNotFoundException>(() => service.GetDraftAsync(Cph, "user-a", token));
        await Should.ThrowAsync<SubmissionNotFoundException>(() => service.GetDraftAsync(Cph, "user-a", token));
        repository.Stored.ShouldBeEmpty();

        var created = await service.ReplaceDraftAsync(Cph, "user-a", token);
        var read = await service.GetDraftAsync(Cph, "user-a", token);

        read.SubmissionId.ShouldBe(created.SubmissionId);
        read.CreatedDate.ShouldBe(created.CreatedDate);
        created.Status.ShouldBe(SubmissionStatus.Draft);
        created.Animals.ShouldBeEmpty();
    }

    /// <summary>Replace deletes every draft of the user on the CPH, however many, and logs old and new ids but not the user key.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task ReplaceDraftShouldDeleteEveryDraftOfTheUserAndLogTheIds()
    {
        const string userKey = "secret-user-key";
        var repository = new InMemorySubmissionRepository();
        var logger = new RecordingLogger();
        var service = new SubmissionService(repository, new RecordingSubmissionTransfer(), TimeProvider.System, logger);
        var token = TestContext.Current.CancellationToken;
        var older = Draft("AAA-AAA-AAA", userKey, DateTime.UtcNow.AddDays(-2));
        var newer = Draft("BBB-BBB-BBB", userKey, DateTime.UtcNow.AddDays(-1));
        repository.Seed(older);
        repository.Seed(newer);

        var created = await service.ReplaceDraftAsync(Cph, userKey, token);

        repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe(created.SubmissionId);
        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.ShouldContain("AAA-AAA-AAA");
        entry.ShouldContain("BBB-BBB-BBB");
        entry.ShouldContain(created.SubmissionId);
        entry.ShouldNotContain("user-key");
    }

    /// <summary>Replace retries after losing the insert to a concurrent request, then gives up after three attempts.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task ReplaceDraftShouldRetryAfterADuplicateKeyAndGiveUpAfterThreeAttempts()
    {
        var repository = new InMemorySubmissionRepository { DraftCreatedByAnotherRequest = Draft("AAA-AAA-AAA", "user-a", DateTime.UtcNow) };
        var service = new SubmissionService(repository, new RecordingSubmissionTransfer(), TimeProvider.System, NullLogger<SubmissionService>.Instance);
        var token = TestContext.Current.CancellationToken;

        var created = await service.ReplaceDraftAsync(Cph, "user-a", token);

        repository.Stored.ShouldHaveSingleItem().HashId.ShouldBe(created.SubmissionId);
        repository.HashIdClashes = 3;
        await Should.ThrowAsync<DraftSubmissionCreationException>(() => service.ReplaceDraftAsync(Cph, "user-a", token));
    }

    /// <summary>The user key is opaque and kept out of every log message, including the ownership warning.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task NothingLoggedShouldContainTheUserKey()
    {
        const string userKey = "secret-user-key";
        var logger = new RecordingLogger();
        var service = new SubmissionService(
            new InMemorySubmissionRepository(),
            new RecordingSubmissionTransfer(),
            TimeProvider.System,
            logger);
        var token = TestContext.Current.CancellationToken;

        var id = (await service.StartAsync(Cph, userKey, token)).SubmissionId;
        await service.UpsertAnimalAsync(Cph, userKey, id, Animal, new AnimalRequest { Status = ItemStatus.Complete, Data = [] }, token);
        await Should.ThrowAsync<SubmissionNotFoundException>(() => service.GetSubmissionAsync(Cph, "another-user-key", id, token));
        await service.DeleteAnimalAsync(Cph, userKey, id, Animal, token);
        await service.DeleteSubmissionAsync(Cph, userKey, id, token);

        logger.Entries.Count.ShouldBe(4);
        logger.Entries.ShouldAllBe(entry => !entry.Contains("user-key", StringComparison.Ordinal));
    }

    private static SubmissionDocument Draft(string hashId, string? userKey, DateTime created) => new()
    {
        Id = Guid.NewGuid().ToString(),
        HashId = hashId,
        Cph = Cph,
        CreatedDate = created,
        Status = SubmissionStatus.Draft,
        UserKey = userKey,
    };

    private sealed class RecordingLogger : ILogger<SubmissionService>
    {
        public List<string> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(' ', pairs.Select(pair => $"{pair.Key}={pair.Value}"))
                : string.Empty;
            Entries.Add(formatter(state, exception) + " " + values);
        }
    }
}
