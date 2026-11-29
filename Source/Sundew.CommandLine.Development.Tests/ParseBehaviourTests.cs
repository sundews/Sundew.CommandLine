// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParseBehaviourTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Development.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base;
using Sundew.CommandLine.Extensions;

public class ParseBehaviourTests
{
    [Test]
    [Arguments(@"a ""b c"" d")]
    [Arguments(@"-x ""unterminated quote")]
    [Arguments(@"a\ ""b\"" c""")]
    public void ParseCommandLineArguments_When_EnumeratedAgainAfterAPartialEnumeration_Then_ItShouldGiveTheSameArguments(string commandLine)
    {
        var arguments = commandLine.AsMemory().ParseCommandLineArguments();
        var expected = arguments.Select(x => x.ToString()).ToArray();

        _ = arguments.First();
        var result = arguments.Select(x => x.ToString()).ToArray();

        result.Should().Equal(expected);
    }

    [Test]
    public async Task ParseAsync_When_AHandlerThrows_Then_TheExceptionShouldBeInTheReturnedTask()
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new EmptyArguments(), arguments => throw new InvalidOperationException("handler"));

        var task = testee.ParseAsync(Array.Empty<string>());
        Func<Task> act = async () => await task;

        task.IsFaulted.Should().BeTrue();
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("handler");
    }

    [Test]
    public void ParseAsync_When_AHandlerIsCanceled_Then_TheReturnedTaskShouldBeCanceled()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new EmptyArguments(), arguments => throw new OperationCanceledException(cancellationTokenSource.Token));

        var task = testee.ParseAsync(Array.Empty<string>());

        task.IsCanceled.Should().BeTrue();
    }

    [Test]
    public void Parse_When_TheArgumentListIsNull_Then_ItShouldThrowArgumentNullException()
    {
        var testee = new CommandLineParser<int, int>();
        testee.WithArguments(new EmptyArguments(), arguments => R.Success(0));

        Action act = () => testee.Parse((IReadOnlyList<string>)null!);

        act.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("source");
    }

    private sealed class EmptyArguments : IArguments
    {
        public string HelpText => "No arguments.";

        public void Configure(IArgumentsBuilder argumentsBuilder)
        {
        }
    }
}