// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VerbParsingTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class VerbParsingTests
{
    private const string DefaultBump = "patch";
    private const int NextResult = 1;
    private const int ParentResult = 2;
    private const int ChildResult = 3;
    private const int ArgumentsResult = 4;

    [Test]
    public async Task ParseAsync_When_OnlyAVerbIsGiven_Then_TheVerbHandlerShouldRunWithDefaultValues()
    {
        var testee = new CommandLineParser<int, int>();
        NextVersionVerb? handledVerb = null;
        testee.AddVerb(new NextVersionVerb(), verb =>
        {
            handledVerb = verb;
            return R.Success(NextResult);
        });

        var result = await testee.ParseAsync(new[] { "next" });

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(NextResult);
        handledVerb.Should().NotBeNull();
        handledVerb!.Bump.Should().Be(DefaultBump);
        handledVerb.IsDryRun.Should().BeFalse();
    }

    [Test]
    public void Parse_When_OnlyAVerbIsGiven_Then_TheVerbHandlerShouldRun()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new NextVersionVerb(), verb => R.Success(NextResult));

        var result = testee.Parse("next");

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(NextResult);
    }

    [Test]
    public async Task ParseAsync_When_OnlyANestedVerbIsGiven_Then_TheNestedVerbHandlerShouldRun()
    {
        var testee = CreateNestedVerbParser();

        var result = await testee.ParseAsync(new[] { "a", "b" });

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(ChildResult);
    }

    [Test]
    public async Task ParseAsync_When_OnlyTheParentOfANestedVerbIsGiven_Then_TheParentVerbHandlerShouldRun()
    {
        var testee = CreateNestedVerbParser();

        var result = await testee.ParseAsync(new[] { "a" });

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(ParentResult);
    }

    [Test]
    [Arguments(new[] { "next", "-b", "minor" }, "minor", false)]
    [Arguments(new[] { "next", "--bump", "major", "-d" }, "major", true)]
    [Arguments(new[] { "next", "-d" }, DefaultBump, true)]
    public async Task ParseAsync_When_AVerbIsFollowedByOptions_Then_TheVerbHandlerShouldRunWithTheOptions(string[] arguments, string expectedBump, bool expectedIsDryRun)
    {
        var testee = new CommandLineParser<int, int>();
        NextVersionVerb? handledVerb = null;
        testee.AddVerb(new NextVersionVerb(), verb =>
        {
            handledVerb = verb;
            return R.Success(NextResult);
        });

        var result = await testee.ParseAsync(arguments);

        result.IsSuccess.Should().BeTrue();
        handledVerb!.Bump.Should().Be(expectedBump);
        handledVerb.IsDryRun.Should().Be(expectedIsDryRun);
    }

    [Test]
    public async Task ParseAsync_When_OnlyAVerbIsGivenAndArgumentsAreAlsoConfigured_Then_TheVerbHandlerShouldRun()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new NextVersionVerb(), verb => R.Success(NextResult));
        testee.WithArguments(new NextVersionVerb(), arguments => R.Success(ArgumentsResult));

        var result = await testee.ParseAsync(new[] { "next" });

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(NextResult);
    }

    [Test]
    public async Task ParseAsync_When_OnlyAnUnknownVerbIsGiven_Then_ResultShouldBeArgumentsNotConfiguredOrUnknownVerb()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new NextVersionVerb(), verb => R.Success(NextResult));

        var result = await testee.ParseAsync(new[] { "unknown" });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.ArgumentsNotConfiguredOrUnknownVerb);
    }

    [Test]
    public async Task ParseAsync_When_NoArgumentsAreGiven_Then_ResultShouldBeArgumentsNotConfiguredOrUnknownVerb()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new NextVersionVerb(), verb => R.Success(NextResult));

        var result = await testee.ParseAsync(System.Array.Empty<string>());

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.ArgumentsNotConfiguredOrUnknownVerb);
    }

    private static CommandLineParser<int, int> CreateNestedVerbParser()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(
            new NamedVerb("a"),
            verb => R.Success(ParentResult),
            verbBuilder => verbBuilder.AddVerb(new NamedVerb("b"), verb => R.Success(ChildResult)));
        return testee;
    }

    private sealed class NextVersionVerb : IVerb
    {
        public string Bump { get; private set; } = DefaultBump;

        public bool IsDryRun { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "next";

        public string? ShortName => null;

        public string HelpText => "Computes the next version.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("b", "bump", () => this.Bump, value => this.Bump = value, "The part of the version to bump.");
            argumentsBuilder.AddSwitch("d", "dry-run", this.IsDryRun, value => this.IsDryRun = value, "Only prints the version.");
        }
    }

    private sealed class NamedVerb : IVerb
    {
        public NamedVerb(string name)
        {
            this.Name = name;
        }

        public IVerb? NextVerb => null;

        public string Name { get; }

        public string? ShortName => null;

        public string HelpText => $"The {this.Name} verb.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
        }
    }
}