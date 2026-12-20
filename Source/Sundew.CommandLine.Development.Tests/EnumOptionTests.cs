// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumOptionTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class EnumOptionTests
{
    public enum Level
    {
        High = 5,
        Low = -1,
        Medium = 2,
    }

    [Test]
    [Arguments("level -o high -r low -c medium", Level.High, Level.Low, Level.Medium)]
    [Arguments("level -o l -r m -c h", Level.Low, Level.Medium, Level.High)]
    public async Task ParseAsync_When_EnumOptionsTakeTheirValuesFromTheEnum_Then_EachValueShouldBeParsed(string commandLine, Level expectedOptional, Level expectedRequired, Level expectedChoice)
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new LevelVerb(), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Optional.Should().Be(expectedOptional);
        verb.Required.Should().Be(expectedRequired);
        verb.Choice.Should().Be(expectedChoice);
    }

    [Test]
    public async Task ParseAsync_When_HelpIsRequested_Then_EachEnumOptionShouldListTheValuesInTheOrderOfEnumGetValues()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new LevelVerb(), verb => R.Success(0));

        var result = await testee.ParseAsync("level -?");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
        result.Error.Message.Should().Contain("Optional: [m]edium, [h]igh, [l]ow");
        result.Error.Message.Should().Contain("Required: [m]edium, [h]igh, [l]ow");
        result.Error.Message.Should().Contain("Choice: [m]edium, [h]igh, [l]ow");
    }

    private sealed class LevelVerb : IVerb
    {
        public Level Optional { get; private set; } = Level.Medium;

        public Level Required { get; private set; } = Level.Medium;

        public Level Choice { get; private set; } = Level.Medium;

        public IVerb? NextVerb => null;

        public string Name => "level";

        public string? ShortName => null;

        public string HelpText => "Sets levels.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptionalEnum("o", "optional", () => this.Optional, value => this.Optional = value, "Optional: {0}");
            argumentsBuilder.AddRequiredEnum("r", "required", () => this.Required, value => this.Required = value, "Required: {0}");
            argumentsBuilder.RequireAnyOf("choice", choice => choice
                .AddEnum("c", "choice", () => this.Choice, value => this.Choice = value, "Choice: {0}"));
        }
    }
}
