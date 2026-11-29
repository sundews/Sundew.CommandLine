// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpRequestTests.cs" company="Sundews">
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

public class HelpRequestTests
{
    [Test]
    [Arguments("files -h")]
    [Arguments("files a b -h")]
    [Arguments("files a b --help")]
    public async Task ParseAsync_When_HelpIsRequestedAfterValues_Then_TheHelpTextShouldShowTheDefaultOfTheValues(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", "Lists files."), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
        result.Error.Message.Should().Contain("Default: *");
        result.Error.Message.Should().Contain("Default: out");
        result.Error.Message.Should().NotContain("Default: a");
    }

    [Test]
    [Arguments("files {x} -h")]
    [Arguments("files {0} {1} -h")]
    public async Task ParseAsync_When_HelpIsRequestedAfterAValueWithBraces_Then_ResultShouldBeHelpRequested(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", "Lists files."), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    [Test]
    [Arguments("-h")]
    [Arguments("files -h")]
    public async Task ParseAsync_When_HelpIsRequestedAndHelpTextsContainBraces_Then_TheHelpTextShouldContainThem(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", "Lists {package} files.", "{current directory}"), verb => R.Success(0));
        testee.WithArguments(new HelpArguments("Runs {0}."), arguments => R.Success(1));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
        result.Error.Message.Should().Contain("Lists {package} files.");
        result.Error.Message.Should().Contain("Default: {current directory}");
        result.Error.Message.Should().Contain("Runs {0}.");
    }

    [Test]
    [Arguments("-h")]
    [Arguments("?")]
    [Arguments("files -h")]
    public async Task ParseAsync_When_HelpIsRequestedAndHelpTextsAreEmpty_Then_ResultShouldBeHelpRequested(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", string.Empty, null, string.Empty), verb => R.Success(0));
        testee.WithArguments(new HelpArguments(string.Empty), arguments => R.Success(1));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
        result.Error.Message.Should().Contain("files");
    }

    [Test]
    [Arguments("files a ?", new[] { "a", "?" })]
    [Arguments("files a -v ?", new[] { "a", "?" })]
    public async Task ParseAsync_When_AQuestionMarkFollowsAValue_Then_ItShouldBeAValue(string commandLine, string[] expectedFiles)
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new HelpVerb("files", "Lists files."), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        verb.Files.Should().Equal(expectedFiles);
    }

    [Test]
    [Arguments("files ?")]
    [Arguments("files -v ?")]
    public async Task ParseAsync_When_AQuestionMarkComesBeforeAnyValue_Then_ResultShouldBeHelpRequested(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", "Lists files."), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    [Test]
    public async Task Generate_When_ASecondValueIsAQuestionMark_Then_ParsingTheResultShouldGiveTheSameValues()
    {
        var generated = new CommandLineGenerator().Generate(new TwoValues { First = "a", Second = "?" });
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new TwoValues(), arguments => R.Success(0));

        var result = await testee.ParseAsync(generated.Value);

        generated.IsSuccess.Should().BeTrue();
        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.First.Should().Be("a");
        arguments.Second.Should().Be("?");
    }

    [Test]
    public async Task ParseAsync_When_TheParserCultureDiffersFromTheCurrentCulture_Then_HelpAndResetDefaultsShouldUseTheParserCulture()
    {
        var currentCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var testee = new CommandLineParser<int, int>(new Settings(cultureInfo: CultureInfo.GetCultureInfo("de-DE")));
            var arguments = testee.WithArguments(new Ratios(), arguments => R.Success(0));

            var helpResult = await testee.ParseAsync("-h");
            var firstResult = await testee.ParseAsync("-f 4,5 7,5");
            var firstRatio = arguments.Ratio;
            var firstFactor = arguments.Factor;
            var secondResult = await testee.ParseAsync(string.Empty);

            helpResult.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
            helpResult.Error.Message.Should().Contain("Default: 1,5");
            helpResult.Error.Message.Should().Contain("Default: 2,5");
            firstResult.IsSuccess.Should().BeTrue();
            firstRatio.Should().Be(7.5);
            firstFactor.Should().Be(4.5);
            secondResult.IsSuccess.Should().BeTrue();
            arguments.Ratio.Should().Be(1.5);
            arguments.Factor.Should().Be(2.5);
        }
        finally
        {
            CultureInfo.CurrentCulture = currentCulture;
        }
    }

    [Test]
    [Arguments("files -o x -h")]
    [Arguments("files -o x --help")]
    [Arguments("files -o x -?")]
    [Arguments("files a -o x -h")]
    public async Task ParseAsync_When_HelpIsRequestedAfterAnOption_Then_ResultShouldBeHelpRequested(string commandLine)
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new HelpVerb("files", "Lists files."), verb => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    [Test]
    public async Task ParseAsync_When_HelpIsRequestedAfterAnOptionInsideANestedOption_Then_ResultShouldBeHelpRequested()
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new HelpNestingArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync("-n -f 4 -h");

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ParserErrorType.HelpRequested);
    }

    private sealed class HelpNestingArguments : IArguments
    {
        public Ratios? Nested { get; private set; }

        public string HelpText => "Nesting arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("n", "nested", this.Nested, () => new Ratios(), value => this.Nested = value, "Nested arguments.");
        }
    }

    private sealed class Ratios : IArguments
    {
        public double Ratio { get; private set; } = 1.5;

        public double Factor { get; private set; } = 2.5;

        public string HelpText => "Ratios.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptional("f", "factor", ci => this.Factor.ToString(ci), (value, ci) => this.Factor = double.Parse(value, NumberStyles.Float, ci), "The factor.");
            argumentsBuilder.AddOptionalValue("ratio", ci => this.Ratio.ToString(ci), (value, ci) => this.Ratio = double.Parse(value, NumberStyles.Float, ci), "The ratio.");
        }
    }

    private sealed class HelpVerb : IVerb
    {
        private readonly string? filesDefaultText;
        private readonly string argumentHelpText;

        public HelpVerb(string name, string helpText, string? filesDefaultText = null, string argumentHelpText = "Some help.")
        {
            this.Name = name;
            this.HelpText = helpText;
            this.filesDefaultText = filesDefaultText;
            this.argumentHelpText = argumentHelpText;
        }

        public List<string> Files { get; } = new() { "*" };

        public string Output { get; private set; } = "out";

        public bool IsVerbose { get; private set; }

        public IVerb? NextVerb => null;

        public string Name { get; }

        public string? ShortName => null;

        public string HelpText { get; }

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddSwitch("v", "verbose", this.IsVerbose, value => this.IsVerbose = value, this.argumentHelpText);
            argumentsBuilder.AddOptional("o", "output", () => this.Output, value => this.Output = value, this.argumentHelpText);
            argumentsBuilder.AddOptionalValues("files", this.Files, this.argumentHelpText, defaultValueText: this.filesDefaultText);
        }
    }

    private sealed class HelpArguments : IArguments
    {
        public HelpArguments(string helpText)
        {
            this.HelpText = helpText;
        }

        public string? Name { get; private set; }

        public string HelpText { get; }

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptionalValue("name", () => this.Name, value => this.Name = value, this.HelpText);
        }
    }

    private sealed class TwoValues : IArguments
    {
        public string First { get; set; } = string.Empty;

        public string Second { get; set; } = string.Empty;

        public string HelpText => "Two values.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequiredValue("first", () => this.First, value => this.First = value, "The first.");
            argumentsBuilder.AddRequiredValue("second", () => this.Second, value => this.Second = value, "The second.");
        }
    }
}