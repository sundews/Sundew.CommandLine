// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueParsingTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class ValueParsingTests
{
    [Test]
    [Arguments("record 1.2.3 -p nuget/X")]
    [Arguments("record -p nuget/X 1.2.3")]
    [Arguments("record --package nuget/X 1.2.3")]
    [Arguments("record 1.2.3 --package nuget/X")]
    public async Task ParseAsync_When_AValueIsGivenBeforeOrAfterAnOption_Then_BothShouldBeParsed(string commandLine)
    {
        var (testee, verb) = CreateRecordParser();

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Version.Should().Be("1.2.3");
        verb.Package.Should().Be("nuget/X");
    }

    [Test]
    [Arguments("copy a b -m fast -v")]
    [Arguments("copy a -m fast b -v")]
    [Arguments("copy -m fast a -v b")]
    [Arguments("copy -v -m fast a b")]
    public async Task ParseAsync_When_ValuesAreGivenBetweenOptions_Then_AllShouldBeParsed(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new CopyVerb(), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Source.Should().Be("a");
        verb.Target.Should().Be("b");
        verb.Mode.Should().Be("fast");
        verb.IsVerbose.Should().BeTrue();
    }

    [Test]
    [Arguments("record 1.2.3 extra", "extra")]
    [Arguments("record 1.2.3 -p nuget/X extra", "extra")]
    [Arguments("record -p nuget/X 1.2.3 4.5.6", "4.5.6")]
    public async Task ParseAsync_When_TooManyValuesAreGiven_Then_ResultShouldBeAParserErrorInsteadOfAnException(string commandLine, string unexpectedValue)
    {
        var (testee, _) = CreateRecordParser();

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.TooManyValues);
        result.Error.Message.Should().Contain(unexpectedValue);
    }

    [Test]
    public async Task ParseAsync_When_AnUnknownOptionFollowsAValue_Then_ResultShouldBeUnknownOption()
    {
        var (testee, _) = CreateRecordParser();

        var result = await testee.ParseAsync("record 1.2.3 -x");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.UnknownOption);
    }

    [Test]
    public async Task ParseAsync_When_HelpIsRequestedAfterAValue_Then_ResultShouldBeHelpRequested()
    {
        var (testee, _) = CreateRecordParser();

        var result = await testee.ParseAsync("record 1.2.3 -h");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    [Test]
    public async Task ParseAsync_When_TheRequiredValueIsMissing_Then_ResultShouldBeRequiredArgumentMissing()
    {
        var (testee, _) = CreateRecordParser();

        var result = await testee.ParseAsync("record -p nuget/X");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.RequiredArgumentMissing);
    }

    [Test]
    public async Task ParseAsync_When_AnEscapedValueStartingWithADashIsFollowedByAnOption_Then_BothShouldBeParsed()
    {
        var (testee, verb) = CreateRecordParser();

        var result = await testee.ParseAsync(new[] { "record", @"\-1", "-p", "nuget/X" });

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Version.Should().Be("-1");
        verb.Package.Should().Be("nuget/X");
    }

    [Test]
    public async Task ParseAsync_When_TheSameParserParsesTwice_Then_TheValueShouldComeFromTheSecondCommandLine()
    {
        var (testee, verb) = CreateRecordParser();

        var firstResult = await testee.ParseAsync("record 1.2.3");
        var secondResult = await testee.ParseAsync("record 4.5.6");

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        verb.Version.Should().Be("4.5.6");
    }

    [Test]
    public async Task ParseAsync_When_AValueCannotBeDeserialized_Then_ResultShouldBeASerializationError()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new CountVerb(), verb => R.Success(verb.Count));

        var result = await testee.ParseAsync("count abc");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.SerializationException);
    }

    [Test]
    [Arguments("deploy-key add nuget/A* --account acme", new[] { "nuget/A*" })]
    [Arguments("deploy-key add --account acme nuget/A*", new[] { "nuget/A*" })]
    [Arguments("deploy-key add nuget/A* --account acme nuget/B*", new[] { "nuget/A*", "nuget/B*" })]
    [Arguments("deploy-key add nuget/A* nuget/B* --account acme nuget/C*", new[] { "nuget/A*", "nuget/B*", "nuget/C*" })]
    public async Task ParseAsync_When_AListValueIsMixedWithOptions_Then_TheListShouldContainAllPositionalArguments(string commandLine, string[] expectedPatterns)
    {
        var testee = new CommandLineParser<int, int>();
        AddDeployKeyVerb deployKeyAddVerb = null!;
        testee.AddVerb(
            new DeployKeyVerb(),
            verb => R.Success(0),
            verbBuilder => deployKeyAddVerb = verbBuilder.AddVerb(new AddDeployKeyVerb(), verb => R.Success(1)));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        result.Value.Should().Be(1);
        deployKeyAddVerb.Patterns.Should().Equal(expectedPatterns);
        deployKeyAddVerb.Account.Should().Be("acme");
    }

    [Test]
    [Arguments("files -v", new[] { "*" })]
    [Arguments("files a -v b", new[] { "a", "b" })]
    [Arguments("files a b", new[] { "a", "b" })]
    public async Task ParseAsync_When_AnOptionalListValueIsGivenOrNot_Then_ItShouldContainTheGivenValuesOrTheDefault(string commandLine, string[] expectedFiles)
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new FilesVerb(), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Files.Should().Equal(expectedFiles);
    }

    [Test]
    public async Task ParseAsync_When_AListOptionIsFollowedByAnEmptyArgument_Then_TheEmptyArgumentShouldBeAddedToTheList()
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new FilesVerb(), verb => R.Success(0));

        var result = await testee.ParseAsync(new[] { "files", "-e", "a", string.Empty });

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Excludes.Should().Equal("a", string.Empty);
    }

    [Test]
    [Arguments("-n -s 4 file.txt")]
    [Arguments("file.txt -n -s 4")]
    public async Task ParseAsync_When_AValueFollowsANestedOption_Then_TheValueShouldBelongToTheOuterArguments(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new OuterArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.File.Should().Be("file.txt");
        arguments.Nested.Should().NotBeNull();
        arguments.Nested!.Size.Should().Be(4);
    }

    private static (CommandLineParser<int, int> Parser, RecordVerb Verb) CreateRecordParser()
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new RecordVerb(), verb => R.Success(0));
        return (testee, verb);
    }

    private sealed class RecordVerb : IVerb
    {
        public string Version { get; private set; } = string.Empty;

        public string? Package { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "record";

        public string? ShortName => null;

        public string HelpText => "Records a version.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("p", "package", () => this.Package, value => this.Package = value, "The package.");
            argumentsBuilder.AddRequiredValue("version", () => this.Version, value => this.Version = value, "The version.");
        }
    }

    private sealed class CopyVerb : IVerb
    {
        public string Source { get; private set; } = string.Empty;

        public string Target { get; private set; } = string.Empty;

        public string? Mode { get; private set; }

        public bool IsVerbose { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "copy";

        public string? ShortName => null;

        public string HelpText => "Copies a file.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("m", "mode", () => this.Mode, value => this.Mode = value, "The mode.");
            argumentsBuilder.AddSwitch("v", "verbose", this.IsVerbose, value => this.IsVerbose = value, "Verbose output.");
            argumentsBuilder.AddRequiredValue("source", () => this.Source, value => this.Source = value, "The source.");
            argumentsBuilder.AddRequiredValue("target", () => this.Target, value => this.Target = value, "The target.");
        }
    }

    private sealed class CountVerb : IVerb
    {
        public int Count { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "count";

        public string? ShortName => null;

        public string HelpText => "Counts.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequiredValue("count", ci => this.Count.ToString(ci), (value, ci) => this.Count = int.Parse(value, NumberStyles.Integer, ci), "The count.");
        }
    }

    private sealed class DeployKeyVerb : IVerb
    {
        public IVerb? NextVerb => null;

        public string Name => "deploy-key";

        public string? ShortName => null;

        public string HelpText => "Manages deploy keys.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
        }
    }

    private sealed class AddDeployKeyVerb : IVerb
    {
        public List<string> Patterns { get; } = new();

        public string? Account { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "add";

        public string? ShortName => null;

        public string HelpText => "Adds a deploy key.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("a", "account", () => this.Account, value => this.Account = value, "The account.");
            argumentsBuilder.AddRequiredValues("patterns", this.Patterns, "The package patterns.");
        }
    }

    private sealed class FilesVerb : IVerb
    {
        public List<string> Files { get; } = new() { "*" };

        public List<string> Excludes { get; } = new();

        public bool IsVerbose { get; private set; }

        public IVerb? NextVerb => null;

        public string Name => "files";

        public string? ShortName => null;

        public string HelpText => "Lists files.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddSwitch("v", "verbose", this.IsVerbose, value => this.IsVerbose = value, "Verbose output.");
            argumentsBuilder.AddOptionalList("e", "excludes", this.Excludes, "The excludes.");
            argumentsBuilder.AddOptionalValues("files", this.Files, "The files.");
        }
    }

    private sealed class OuterArguments : IArguments
    {
        public string File { get; private set; } = string.Empty;

        public NestedArguments? Nested { get; private set; }

        public string HelpText => "Outer arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("n", "nested", this.Nested, () => new NestedArguments(), value => this.Nested = value, "Nested arguments.");
            argumentsBuilder.AddRequiredValue("file", () => this.File, value => this.File = value, "The file.");
        }
    }

    private sealed class NestedArguments : IArguments
    {
        public int Size { get; private set; }

        public string HelpText => "Nested arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("s", "size", ci => this.Size.ToString(ci), (value, ci) => this.Size = int.Parse(value, NumberStyles.Integer, ci), "The size.");
        }
    }
}