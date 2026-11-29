// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedOptionTests.cs" company="Sundews">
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

public class NestedOptionTests
{
    [Test]
    [Arguments("-n -q file.txt")]
    [Arguments("-n -q -o x file.txt")]
    [Arguments("file.txt -n -q -o x")]
    public async Task ParseAsync_When_ANestedOptionThatTookOnlySwitchesIsFollowedByOuterArguments_Then_TheyShouldBelongToTheOuterArguments(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new Outer(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.File.Should().Be("file.txt");
        arguments.Nested!.IsQuiet.Should().BeTrue();
    }

    [Test]
    public async Task ParseAsync_When_ANestedOptionWithValuesIsGivenTwice_Then_TheLastOneShouldWin()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new Outer(), arguments => R.Success(0));

        var result = await testee.ParseAsync("-c http://a org -c http://b org2 file.txt");

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Connection!.Uri.Should().Be("http://b");
        arguments.Connection.Organization.Should().Be("org2");
        arguments.File.Should().Be("file.txt");
    }

    [Test]
    public async Task ParseAsync_When_ANestedOptionWithOptionsIsGivenTwice_Then_TheLastOneShouldWin()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new Outer(), arguments => R.Success(0));

        var result = await testee.ParseAsync("-n -s 4 -n -s 5 file.txt");

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Nested!.Size.Should().Be(5);
    }

    [Test]
    public async Task ParseAsync_When_TheSameParserParsesANestedOptionTwice_Then_TheNestedArgumentsShouldComeFromTheSecondCommandLine()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new Outer(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-c http://a org file.txt");
        var secondResult = await testee.ParseAsync("-c http://b org2 file.txt");

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        arguments.Connection!.Uri.Should().Be("http://b");
        arguments.Connection.Organization.Should().Be("org2");
    }

    [Test]
    [Arguments("-n -q -h")]
    [Arguments("-n -q --help")]
    [Arguments("-n -q -?")]
    [Arguments("-n -q ?")]
    public async Task ParseAsync_When_HelpIsRequestedAfterANestedOptionThatTookOnlySwitches_Then_ResultShouldBeHelpRequested(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new OuterWithList(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    [Test]
    [Arguments("a -n -q ?")]
    [Arguments("a -n -s 1 ?")]
    [Arguments("-n -q a ?")]
    public async Task ParseAsync_When_AQuestionMarkFollowsAnOuterValueAndANestedOption_Then_ItShouldBeAnOuterValue(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new OuterWithList(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Files.Should().Equal("a", "?");
        arguments.Nested.Should().NotBeNull();
    }

    [Test]
    [Arguments("-l -p x ?", ParserErrorType.HelpRequested)]
    [Arguments("-l -p x", ParserErrorType.InnerParserError)]
    public async Task ParseAsync_When_ANestedOptionMissesARequiredOption_Then_AHelpRequestShouldStillBeHelp(string commandLine, ParserErrorType expectedErrorType)
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new OuterWithList(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(expectedErrorType);
    }

    [Test]
    [Arguments("-l -u me -h host")]
    [Arguments("-h host -l -u me")]
    [Arguments("-l -u me -? -h host")]
    public async Task ParseAsync_When_AnOuterOptionOrSwitchNamedLikeAHelpTokenFollowsANestedOption_Then_ItShouldBeParsed(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new HostArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Host.Should().Be("host");
        arguments.Login!.User.Should().Be("me");
    }

    private sealed class HostArguments : IArguments
    {
        public string Host { get; private set; } = string.Empty;

        public bool IsQuestion { get; private set; }

        public Login? Login { get; private set; }

        public string HelpText => "Arguments with an option named like a help token.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequired("h", "host", () => this.Host, value => this.Host = value, "The host.");
            argumentsBuilder.AddSwitch("?", "question", this.IsQuestion, value => this.IsQuestion = value, "A switch named like a help token.");
            argumentsBuilder.AddOptional("l", "login", this.Login, () => new Login(), value => this.Login = value, "A login.");
        }
    }

    private sealed class OuterWithList : IArguments
    {
        public List<string> Files { get; } = new();

        public Nested? Nested { get; private set; }

        public Login? Login { get; private set; }

        public string HelpText => "Outer arguments with a list value.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("n", "nested", this.Nested, () => new Nested(), value => this.Nested = value, "Nested arguments.");
            argumentsBuilder.AddOptional("l", "login", this.Login, () => new Login(), value => this.Login = value, "A login.");
            argumentsBuilder.AddOptionalValues("files", this.Files, "The files.");
        }
    }

    private sealed class Outer : IArguments
    {
        public string File { get; private set; } = string.Empty;

        public string? Other { get; private set; }

        public Nested? Nested { get; private set; }

        public Connection? Connection { get; private set; }

        public string HelpText => "Outer arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("n", "nested", this.Nested, () => new Nested(), value => this.Nested = value, "Nested arguments.");
            argumentsBuilder.AddOptional("c", "connection", this.Connection, () => new Connection(), value => this.Connection = value, "A connection.");
            argumentsBuilder.AddOptional("o", "other", () => this.Other, value => this.Other = value, "Another option.");
            argumentsBuilder.AddRequiredValue("file", () => this.File, value => this.File = value, "The file.");
        }
    }

    private sealed class Nested : IArguments
    {
        public bool IsQuiet { get; private set; }

        public int Size { get; private set; }

        public string HelpText => "Nested arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddSwitch("q", "quiet", this.IsQuiet, value => this.IsQuiet = value, "Quiet.");
            argumentsBuilder.AddOptional("s", "size", ci => this.Size.ToString(ci), (value, ci) => this.Size = int.Parse(value, NumberStyles.Integer, ci), "The size.");
        }
    }

    private sealed class Connection : IArguments
    {
        public string Uri { get; private set; } = string.Empty;

        public string Organization { get; private set; } = string.Empty;

        public string HelpText => "A connection.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequiredValue("uri", () => this.Uri, value => this.Uri = value, "The uri.");
            argumentsBuilder.AddRequiredValue("organization", () => this.Organization, value => this.Organization = value, "The organization.");
        }
    }

    private sealed class Login : IArguments
    {
        public string User { get; private set; } = string.Empty;

        public string? Password { get; private set; }

        public string HelpText => "A login.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequired("u", "user", () => this.User, value => this.User = value, "The user.");
            argumentsBuilder.AddOptional("p", "password", () => this.Password, value => this.Password = value, "The password.");
        }
    }
}