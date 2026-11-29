// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParserReuseTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class ParserReuseTests
{
    [Test]
    [Arguments("-n a -f x 1", "-o b -f x 1")]
    [Arguments("-n a -f x 1", "-n a -f x")]
    [Arguments("-n a -f x 1", "-n a 1")]
    [Arguments("-n a -l -u me 1", "-n a -l -p x 1")]
    public async Task ParseAsync_When_TheSecondCommandLineMissesARequiredArgument_Then_ResultShouldBeAnError(string firstCommandLine, string secondCommandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new Arguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync(firstCommandLine);
        var secondResult = await testee.ParseAsync(secondCommandLine);

        firstResult.IsSuccess.Should().BeTrue(firstResult.IsSuccess ? string.Empty : firstResult.Error.ToString());
        secondResult.IsSuccess.Should().BeFalse();
        secondResult.Error!.Type.Should().BeOneOf(ParserErrorType.RequiredArgumentMissing, ParserErrorType.InnerParserError);
    }

    [Test]
    public async Task ParseAsync_When_ANestedOptionIsNotGivenTheSecondTime_Then_ItShouldHaveItsConfiguredValue()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new Arguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-n a -l -u me 1");
        var loginAfterFirstParse = arguments.Login;
        var secondResult = await testee.ParseAsync("-n a -f x 1");
        var generated = new CommandLineGenerator().Generate(arguments);

        firstResult.IsSuccess.Should().BeTrue();
        loginAfterFirstParse!.User.Should().Be("me");
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        arguments.Login.Should().BeNull();
        generated.Value.Should().NotContain("-l");
    }

    [Test]
    public async Task ParseAsync_When_ADefaultCannotBeRestoredButTheArgumentIsGivenAgain_Then_TheNewArgumentShouldBeUsed()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new NullableArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-c 5 7");
        var secondResult = await testee.ParseAsync("-c 6 8");

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        arguments.Count.Should().Be(6);
        arguments.Number.Should().Be(8);
    }

    [Test]
    [Arguments("-c 5")]
    [Arguments("7")]
    public async Task ParseAsync_When_ADefaultCannotBeRestoredAndTheArgumentIsNotGivenAgain_Then_ResultShouldBeASerializationError(string secondCommandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new NullableArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-c 5 7");
        var secondResult = await testee.ParseAsync(secondCommandLine);

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.IsSuccess.Should().BeFalse();
        secondResult.Error!.Type.Should().Be(ParserErrorType.SerializationException);
    }

    [Test]
    public async Task ParseAsync_When_ADefaultCannotBeRestoredButTheArgumentWasNeverGiven_Then_ResultShouldBeSuccess()
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new NullableArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync(string.Empty);
        var secondResult = await testee.ParseAsync(string.Empty);

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        arguments.Count.Should().BeNull();
        arguments.Number.Should().BeNull();
    }

    [Test]
    [Arguments("")]
    [Arguments("-x")]
    [Arguments("-h")]
    public async Task ParseAsync_When_ADefaultCouldNotBeRestored_Then_LaterParsesShouldReportItUntilTheArgumentIsGivenAgain(string secondCommandLine)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new NullableArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-c 5 7");
        await testee.ParseAsync(secondCommandLine);
        var thirdResult = await testee.ParseAsync("8");
        var fourthResult = await testee.ParseAsync("-c 6 9");

        firstResult.IsSuccess.Should().BeTrue();
        thirdResult.IsSuccess.Should().BeFalse();
        thirdResult.Error!.Type.Should().Be(ParserErrorType.SerializationException);
        fourthResult.IsSuccess.Should().BeTrue(fourthResult.IsSuccess ? string.Empty : fourthResult.Error.ToString());
        arguments.Count.Should().Be(6);
        arguments.Number.Should().Be(9);
    }

    [Test]
    public async Task ParseAsync_When_ADefaultCouldNotBeRestoredAndARequiredArgumentIsMissing_Then_ResultShouldBeRequiredArgumentMissing()
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new RequiredAndNullableArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-u me -c 5");
        var secondResult = await testee.ParseAsync(string.Empty);

        firstResult.IsSuccess.Should().BeTrue();
        secondResult.Error!.Type.Should().Be(ParserErrorType.RequiredArgumentMissing);
    }

    private sealed class RequiredAndNullableArguments : IArguments
    {
        public string User { get; private set; } = string.Empty;

        public int? Count { get; private set; }

        public string HelpText => "A required option and an option whose default cannot be deserialized.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequired("u", "user", () => this.User, value => this.User = value, "The user.");
            argumentsBuilder.AddOptional("c", "count", ci => this.Count?.ToString(ci) ?? string.Empty, (value, ci) => this.Count = int.Parse(value, NumberStyles.Integer, ci), "The count.");
        }
    }

    private sealed class Arguments : IArguments
    {
        public string Name { get; private set; } = string.Empty;

        public string? Other { get; private set; }

        public string? File { get; private set; }

        public string? Url { get; private set; }

        public Login? Login { get; private set; }

        public string Value { get; private set; } = string.Empty;

        public string HelpText => "Arguments with required members.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequired("n", "name", () => this.Name, value => this.Name = value, "The name.");
            argumentsBuilder.AddOptional("o", "other", () => this.Other, value => this.Other = value, "Another option.");
            argumentsBuilder.RequireAnyOf("source", choice => choice
                .Add("f", "file", () => this.File, value => this.File = value, "The file.")
                .Add("u", "url", () => this.Url, value => this.Url = value, "The url.")
                .Add("l", "login", this.Login, () => new Login(), value => this.Login = value, "A login."));
            argumentsBuilder.AddRequiredValue("value", () => this.Value, value => this.Value = value, "The value.");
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

    private sealed class NullableArguments : IArguments
    {
        public int? Count { get; private set; }

        public int? Number { get; private set; }

        public string HelpText => "Arguments whose defaults cannot be deserialized.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("c", "count", ci => this.Count?.ToString(ci) ?? string.Empty, (value, ci) => this.Count = int.Parse(value, NumberStyles.Integer, ci), "The count.");
            argumentsBuilder.AddOptionalValue("number", ci => this.Number?.ToString(ci) ?? string.Empty, (value, ci) => this.Number = int.Parse(value, NumberStyles.Integer, ci), "The number.");
        }
    }
}