// <copyright file="HubTokenUserKeyTests.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Sdk.Submissions.Tests.Services;

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Defra.Livestock.Sdk.Submissions.Services;
using Defra.Livestock.Sdk.Submissions.Tests.Support;

/// <summary>Verifies the user key read from the hub token.</summary>
public sealed class HubTokenUserKeyTests
{
    /// <summary>Gets the rejected header values.</summary>
    /// <returns>Each case as a set of header values.</returns>
    public static TheoryData<string?[]> RejectedTokens()
    {
        var data = new TheoryData<string?[]>();
        data.Add(Row(string.Empty));
        data.Add(Row(HubTokens.Create("i", "s"), HubTokens.Create("i", "s")));
        data.Add(Row("onlyone"));
        data.Add(Row("a.b"));
        data.Add(Row(HubTokens.Create("i", "s") + ".extra"));
        data.Add(Row("h.!!!notbase64!!!.s"));
        data.Add(Row(HubTokens.FromPayload("not json")));
        data.Add(Row(HubTokens.FromPayload("""["iss","sub"]""")));
        data.Add(Row(HubTokens.FromPayload("""{"sub":"s"}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":"i"}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":1,"sub":"s"}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":"i","sub":""}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":"i","sub":"   "}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":"i\u0000x","sub":"s"}""")));
        data.Add(Row(HubTokens.FromPayload("""{"iss":"i","sub":"s\u0000x"}""")));
        return data;
    }

    /// <summary>A valid token gives the hash of issuer, a zero byte and subject.</summary>
    [Fact]
    public void TryReadShouldReturnTheExpectedKeyForAValidToken()
    {
        var read = HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("https://hub", "user-1")), out var key);

        read.ShouldBeTrue();
        key.ShouldBe(Expected("https://hub", "user-1"));
    }

    /// <summary>The same subject from another issuer is another user.</summary>
    [Fact]
    public void TryReadShouldDifferByIssuer()
    {
        HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("iss-a", "same")), out var first).ShouldBeTrue();
        HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("iss-b", "same")), out var second).ShouldBeTrue();

        first.ShouldNotBe(second);
    }

    /// <summary>The header and signature parts do not affect the key.</summary>
    [Fact]
    public void TryReadShouldIgnoreHeaderAndSignature()
    {
        var other = "eyJhbGciOiJSUzI1NiJ9." + HubTokens.Create("iss", "sub").Split('.')[1] + ".different";

        HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("iss", "sub")), out var first).ShouldBeTrue();
        HubTokenUserKey.TryRead(HubTokens.Context(other), out var second).ShouldBeTrue();

        second.ShouldBe(first);
    }

    /// <summary>The separator stops values that join to the same text from colliding.</summary>
    [Fact]
    public void TryReadShouldNotCollideWhenIssuerAndSubjectShiftCharacters()
    {
        HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("ab", "c")), out var first).ShouldBeTrue();
        HubTokenUserKey.TryRead(HubTokens.Context(HubTokens.Create("a", "bc")), out var second).ShouldBeTrue();

        first.ShouldNotBe(second);
    }

    /// <summary>Payloads whose length leaves each base64 remainder decode.</summary>
    /// <param name="subject">A subject sized to give the remainder.</param>
    /// <param name="remainder">The expected payload length modulo 4.</param>
    [Theory]
    [InlineData("a", 0)]
    [InlineData("ab", 2)]
    [InlineData("abc", 3)]
    public void TryReadShouldDecodeEveryPaddingRemainder(string subject, int remainder)
    {
        var token = HubTokens.Create("i", subject);
        var lengthMod = token.Split('.')[1].Length % 4;

        HubTokenUserKey.TryRead(HubTokens.Context(token), out var key).ShouldBeTrue();
        key.ShouldBe(Expected("i", subject));
        lengthMod.ShouldBe(remainder);
    }

    /// <summary>Unreadable input is refused without throwing.</summary>
    /// <param name="token">The header value, or null for no header.</param>
    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public void TryReadShouldRejectUnreadableInput(string?[] token)
    {
        var context = token.Length == 0
            ? HubTokens.Context()
            : HubTokens.Context(token.Select(value => value!).ToArray());

        HubTokenUserKey.TryRead(context, out var key).ShouldBeFalse();
        key.ShouldBeNull();
    }

    private static string?[] Row(params string?[] values) => values;

    private static string Expected(string issuer, string subject)
    {
        var bytes = Encoding.UTF8.GetBytes(issuer).Append((byte)0).Concat(Encoding.UTF8.GetBytes(subject)).ToArray();
        return Base64Url.EncodeToString(SHA256.HashData(bytes));
    }
}
