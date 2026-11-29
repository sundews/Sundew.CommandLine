// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SeparatorTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class SeparatorTests
{
    private static readonly Settings EqualSignSettings = new(Separators.Create('=', '='));

    [Test]
    [Arguments("-t=5 file.txt")]
    [Arguments("--total=5 file.txt")]
    [Arguments("file.txt -t=5")]
    public async Task ParseAsync_When_SettingsSpecifySeparators_Then_OptionsShouldUseThem(string commandLine)
    {
        var testee = new CommandLineParser<int, int>(EqualSignSettings);
        var arguments = testee.WithArguments(new TotalArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Total.Should().Be(5);
        arguments.File.Should().Be("file.txt");
    }

    [Test]
    public async Task ParseAsync_When_SettingsSpecifySeparators_Then_NestedOptionsShouldUseThem()
    {
        var testee = new CommandLineParser<int, int>(EqualSignSettings);
        var arguments = testee.WithArguments(new TotalArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync("-n -s=4 file.txt");

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Nested!.Size.Should().Be(4);
    }

    [Test]
    public async Task Generate_When_SettingsSpecifySeparators_Then_TheGeneratedCommandLineShouldParseBack()
    {
        var generated = new CommandLineGenerator(EqualSignSettings).Generate(new TotalArguments(7, "a.txt"));
        var testee = new CommandLineParser<int, int>(EqualSignSettings);
        var arguments = testee.WithArguments(new TotalArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(generated.Value);

        generated.IsSuccess.Should().BeTrue();
        result.IsSuccess.Should().BeTrue($"{generated.Value}: {(result.IsSuccess ? string.Empty : result.Error.ToString())}");
        arguments.Total.Should().Be(7);
        arguments.File.Should().Be("a.txt");
    }

    [Test]
    public void CreateHelpText_When_SettingsSpecifySeparators_Then_TheHelpTextShouldShowThem()
    {
        var testee = new CommandLineParser<int, int>(EqualSignSettings);
        testee.WithArguments(new TotalArguments(), arguments => R.Success(0));

        var result = testee.CreateHelpText();

        result.Should().Contain("-t=");
        result.Should().Contain("--total=");
    }

    private sealed class TotalArguments : IArguments
    {
        public TotalArguments(int total = 0, string file = "")
        {
            this.Total = total;
            this.File = file;
        }

        public int Total { get; private set; }

        public string File { get; private set; }

        public NestedArguments? Nested { get; private set; }

        public string HelpText => "Totals.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("t", "total", ci => this.Total.ToString(ci), (value, ci) => this.Total = int.Parse(value, NumberStyles.Integer, ci), "The total.");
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