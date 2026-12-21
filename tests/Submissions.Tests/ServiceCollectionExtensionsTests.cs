// <copyright file="ServiceCollectionExtensionsTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests;

using Defra.Livestock.Sdk.Submissions.Services;
using Defra.Livestock.Sdk.Submissions.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;

/// <summary>Verifies the registrations refuse to start without a way to identify the user.</summary>
public sealed class ServiceCollectionExtensionsTests
{
    private const string UserKeyProviderRequired =
        "An ISubmissionUserKeyProvider must be registered to identify the user of each submission call.";

    /// <summary>The default installation fails at start-up when the host registers no user key provider.</summary>
    /// <returns>The asynchronous test.</returns>
    [Fact]
    public async Task StartupShouldFailWhenNoUserKeyProviderIsRegistered()
    {
        var failure = await Should.ThrowAsync<OptionsValidationException>(
            () => SubmissionTestHost.StartAsync(registerUserKeyProvider: false));

        failure.Failures.ShouldContain(UserKeyProviderRequired);
    }

    /// <summary>A named installation fails at start-up when the host registers no user key provider.</summary>
    [Fact]
    public void StartupShouldFailForANamedInstallationWhenNoUserKeyProviderIsRegistered()
    {
        var services = CreateServices();
        services.AddNamedSubmissions<NotConfiguredSubmissionTransfer>("register");
        using var provider = services.BuildServiceProvider();

        var failure = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        failure.OptionsName.ShouldBe("register");
        failure.Failures.ShouldContain(UserKeyProviderRequired);
    }

    /// <summary>One provider registered by the host satisfies the default and every named installation.</summary>
    [Fact]
    public void OneUserKeyProviderShouldServeDefaultAndNamedInstallations()
    {
        var services = CreateServices();
        services.AddSingleton<ISubmissionUserKeyProvider, StubSubmissionUserKeyProvider>();
        services.AddSingleton<ISubmissionTransfer, NotConfiguredSubmissionTransfer>();
        services.AddSubmissions();
        services.AddNamedSubmissions<NotConfiguredSubmissionTransfer>("register");
        services.AddNamedSubmissions<NotConfiguredSubmissionTransfer>("vetcheck");
        using var provider = services.BuildServiceProvider();

        Should.NotThrow(() => provider.GetRequiredService<IStartupValidator>().Validate());
    }

    /// <summary>The extension registers the hub token provider as a singleton.</summary>
    [Fact]
    public void AddHubTokenSubmissionUserKeyShouldRegisterTheProvider()
    {
        var services = CreateServices();
        services.AddHubTokenSubmissionUserKey();
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<ISubmissionUserKeyProvider>().ShouldBeOfType<HubTokenSubmissionUserKeyProvider>();
    }

    /// <summary>A provider the host registered first is kept.</summary>
    [Fact]
    public void AddHubTokenSubmissionUserKeyShouldKeepAnEarlierProvider()
    {
        var services = CreateServices();
        services.AddSingleton<ISubmissionUserKeyProvider, StubSubmissionUserKeyProvider>();
        services.AddHubTokenSubmissionUserKey();
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<ISubmissionUserKeyProvider>().ShouldBeOfType<StubSubmissionUserKeyProvider>();
    }

    /// <summary>AddSubmissions alone does not register the hub token provider.</summary>
    [Fact]
    public void AddSubmissionsShouldStillFailStartupWithoutAProvider()
    {
        var services = CreateServices();
        services.AddSubmissions();
        using var provider = services.BuildServiceProvider();

        Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate())
            .Failures.ShouldContain(UserKeyProviderRequired);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IMongoDatabase>());
        return services;
    }
}
