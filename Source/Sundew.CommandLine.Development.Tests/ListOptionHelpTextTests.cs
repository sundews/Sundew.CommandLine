// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ListOptionHelpTextTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Collections.Generic;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Sundew.Base;

public class ListOptionHelpTextTests
{
    private const string DefaultValueText = "from the config";

    [Test]
    public void CreateHelpText_When_AListOptionHasADefaultValueText_Then_ItShouldShowOnlyTheDefaultValueText()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new WriteVerb(DefaultValueText, new List<string>()), verb => R.Success(0));

        var result = testee.CreateHelpText();

        Regex.Matches(result, "Default:").Count.Should().Be(1, result);
        result.Should().Contain($"Default: {DefaultValueText}");
        result.Should().NotContain("[none]");
    }

    [Test]
    public void CreateHelpText_When_AListOptionHasADefaultValueTextAndDefaultItems_Then_ItShouldShowOnlyTheDefaultValueText()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new WriteVerb(DefaultValueText, new List<string> { "a.txt" }), verb => R.Success(0));

        var result = testee.CreateHelpText();

        Regex.Matches(result, "Default:").Count.Should().Be(1, result);
        result.Should().Contain($"Default: {DefaultValueText}");
        result.Should().NotContain("a.txt");
    }

    [Test]
    public void CreateHelpText_When_AnEmptyListOptionHasNoDefaultValueText_Then_ItShouldShowNone()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new WriteVerb(null, new List<string>()), verb => R.Success(0));

        var result = testee.CreateHelpText();

        Regex.Matches(result, "Default:").Count.Should().Be(1, result);
        result.Should().Contain("Default: [none]");
    }

    [Test]
    public void CreateHelpText_When_AListOptionWithDefaultItemsHasNoDefaultValueText_Then_ItShouldShowTheItems()
    {
        var testee = new CommandLineParser<int, int>();
        testee.AddVerb(new WriteVerb(null, new List<string> { "a.txt", "b.txt" }), verb => R.Success(0));

        var result = testee.CreateHelpText();

        Regex.Matches(result, "Default:").Count.Should().Be(1, result);
        result.Should().Contain("Default: a.txt b.txt");
    }

    private sealed class WriteVerb : IVerb
    {
        private readonly string? defaultValueText;

        public WriteVerb(string? defaultValueText, List<string> files)
        {
            this.defaultValueText = defaultValueText;
            this.Files = files;
        }

        public List<string> Files { get; }

        public IVerb? NextVerb => null;

        public string Name => "write";

        public string? ShortName => null;

        public string HelpText => "Writes files.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptionalList("w", "write", this.Files, "The files to write.", defaultValueText: this.defaultValueText);
        }
    }
}