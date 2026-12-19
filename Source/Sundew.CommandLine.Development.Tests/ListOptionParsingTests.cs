// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ListOptionParsingTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System.Collections.Generic;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;

public class ListOptionParsingTests
{
    [Test]
    [Arguments("-p a -p b", new[] { "a", "b" })]
    [Arguments("-p a b -p c", new[] { "a", "b", "c" })]
    [Arguments("--project a -p b c --project d", new[] { "a", "b", "c", "d" })]
    [Arguments("-p a -t x -p b", new[] { "a", "b" })]
    public async Task ParseAsync_When_AListOptionIsGivenMoreThanOnce_Then_ItShouldHaveTheValuesOfAllOccurrences(string commandLine, string[] expectedProjects)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new ListArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Projects.Should().Equal(expectedProjects);
    }

    [Test]
    [Arguments("-t a", new[] { "a" })]
    [Arguments("-t a -t b", new[] { "a", "b" })]
    [Arguments("", new[] { "default1", "default2" })]
    public async Task ParseAsync_When_AListOptionHasDefaults_Then_TheFirstOccurrenceShouldReplaceThem(string commandLine, string[] expectedTags)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new ListArguments(), arguments => R.Success(0));

        var result = await testee.ParseAsync(commandLine);

        result.IsSuccess.Should().BeTrue(result.IsSuccess ? string.Empty : result.Error.ToString());
        arguments.Tags.Should().Equal(expectedTags);
    }

    [Test]
    [Arguments("-p c", new[] { "c" }, new[] { "default1", "default2" })]
    [Arguments("-t c -t d", new string[0], new[] { "c", "d" })]
    [Arguments("", new string[0], new[] { "default1", "default2" })]
    public async Task ParseAsync_When_TheParserIsReusedAfterRepeatedListOptions_Then_OnlyTheSecondCommandLineShouldBeUsed(string secondCommandLine, string[] expectedProjects, string[] expectedTags)
    {
        var testee = new CommandLineParser<int, int>();
        var arguments = testee.WithArguments(new ListArguments(), arguments => R.Success(0));

        var firstResult = await testee.ParseAsync("-p a -p b -t x -t y");
        var secondResult = await testee.ParseAsync(secondCommandLine);

        firstResult.IsSuccess.Should().BeTrue(firstResult.IsSuccess ? string.Empty : firstResult.Error.ToString());
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        arguments.Projects.Should().Equal(expectedProjects);
        arguments.Tags.Should().Equal(expectedTags);
    }

    [Test]
    public async Task ParseAsync_When_AVerbIsReusedAfterRepeatedListOptions_Then_OnlyTheSecondCommandLineShouldBeUsed()
    {
        var testee = new CommandLineParser<int, int>();
        var verb = testee.AddVerb(new ListVerb(), verb => R.Success(0));

        var firstResult = await testee.ParseAsync("build -p a -p b");
        var secondResult = await testee.ParseAsync("build -p c -p d");

        firstResult.IsSuccess.Should().BeTrue(firstResult.IsSuccess ? string.Empty : firstResult.Error.ToString());
        secondResult.IsSuccess.Should().BeTrue(secondResult.IsSuccess ? string.Empty : secondResult.Error.ToString());
        verb.Projects.Should().Equal("c", "d");
    }

    private sealed class ListArguments : IArguments
    {
        public List<string> Projects { get; } = new();

        public List<string> Tags { get; } = new() { "default1", "default2" };

        public string HelpText => "List arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddOptionalList("p", "project", this.Projects, "The projects");
            argumentsBuilder.AddOptionalList("t", "tag", this.Tags, "The tags");
        }
    }

    private sealed class ListVerb : IVerb
    {
        public List<string> Projects { get; } = new();

        public IVerb? NextVerb => null;

        public string Name => "build";

        public string? ShortName => null;

        public string HelpText => "Builds projects.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
            argumentsBuilder.AddRequiredList("p", "project", this.Projects, "The projects");
        }
    }
}
