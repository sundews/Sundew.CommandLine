// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CommandLineParser{TSuccess,TError}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sundew.Base;
using Sundew.CommandLine.Internal;
using Sundew.CommandLine.Internal.Verbs;

/// <summary>
/// Implementation of the command line parser.
/// </summary>
/// <typeparam name="TSuccess">The type of the success.</typeparam>
/// <typeparam name="TError">The type of the error.</typeparam>
/// <seealso cref="Sundew.CommandLine.ICommandLineParser{TSuccess, TError}" />
/// <seealso cref="Sundew.CommandLine.ICommandLineBuilder{TSuccess, TError}" />
public sealed class CommandLineParser<TSuccess, TError> : ICommandLineParser<TSuccess, TError>, ICommandLineBuilder<TSuccess, TError>, ICommandLineHelper
{
    private const string ArgumentsOrVerbsWereNotConfiguredText = "Arguments and/or verbs were not configured.";
    private const string ArgumentsWereNotConfiguredOrAnUnknownVerbWasUsedText = "Either arguments were not configured or an unknown verb was used.";
    private readonly CommandLineArgumentsParser commandLineArgumentsParser = new();
    private readonly VerbRegistry<TSuccess, TError> verbRegistry = new(NullVerb.Instance, verb => R.From(false, default(TSuccess)!, new ParserError<TError>(ParserErrorType.UnknownVerb, "Null verb")), null);
    private ArgumentsAction<TSuccess, TError>? argumentsAction;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommandLineParser{TSuccess, TError}"/> class.
    /// </summary>
    public CommandLineParser()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CommandLineParser{TSuccess, TError}"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    public CommandLineParser(Settings settings)
        : this()
    {
        this.Settings = settings;
    }

    /// <summary>
    /// Gets the settings.
    /// </summary>
    public Settings Settings { get; } = new Settings();

    /// <summary>
    /// Adds the verb.
    /// </summary>
    /// <typeparam name="TVerb">The type of the verb.</typeparam>
    /// <param name="verb">The verb.</param>
    /// <param name="verbHandler">The verb handler.</param>
    /// <returns>The verb.</returns>
    public TVerb AddVerb<TVerb>(TVerb verb, Func<TVerb, R<TSuccess, ParserError<TError>>> verbHandler)
        where TVerb : IVerb
    {
        this.verbRegistry.AddVerb(verb, verbHandler, null);
        return verb;
    }

    /// <summary>Adds the verb.</summary>
    /// <typeparam name="TVerb">The type of the verb.</typeparam>
    /// <param name="verb">The verb.</param>
    /// <param name="verbHandler">The verb handler.</param>
    /// <param name="verbBuilderAction">The verb builder function.</param>
    /// <returns>The verb.</returns>
    public TVerb AddVerb<TVerb>(TVerb verb, Func<TVerb, R<TSuccess, ParserError<TError>>> verbHandler, Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
        where TVerb : IVerb
    {
        this.verbRegistry.AddVerb(verb, verbHandler, verbBuilderAction);
        return verb;
    }

    /// <summary>
    /// Adds the verb.
    /// </summary>
    /// <typeparam name="TVerb">The type of the verb.</typeparam>
    /// <param name="verb">The verb.</param>
    /// <param name="verbHandler">The verb handler.</param>
    /// <returns>The verb.</returns>
    public TVerb AddVerb<TVerb>(TVerb verb, Func<TVerb, ValueTask<R<TSuccess, ParserError<TError>>>> verbHandler)
        where TVerb : IVerb
    {
        this.verbRegistry.AddVerb(verb, verbHandler, null);
        return verb;
    }

    /// <summary>Adds the verb.</summary>
    /// <typeparam name="TVerb">The type of the verb.</typeparam>
    /// <param name="verb">The verb.</param>
    /// <param name="verbHandler">The verb handler.</param>
    /// <param name="verbBuilderAction">The verb builder function.</param>
    /// <returns>The verb.</returns>
    public TVerb AddVerb<TVerb>(TVerb verb, Func<TVerb, ValueTask<R<TSuccess, ParserError<TError>>>> verbHandler, Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
        where TVerb : IVerb
    {
        this.verbRegistry.AddVerb(verb, verbHandler, verbBuilderAction);
        return verb;
    }

    /// <summary>
    /// Specifies the default arguments for parsing (non verb mode).
    /// </summary>
    /// <typeparam name="TArguments">The type of the arguments.</typeparam>
    /// <param name="arguments">The arguments.</param>
    /// <param name="argumentsHandler">The arguments handler.</param>
    /// <returns>The arguments.</returns>
    public TArguments WithArguments<TArguments>(TArguments arguments, Func<TArguments, R<TSuccess, ParserError<TError>>> argumentsHandler)
        where TArguments : IArguments
    {
        this.argumentsAction = new ArgumentsAction<TSuccess, TError>(arguments, x => argumentsHandler((TArguments)x));
        return arguments;
    }

    /// <summary>
    /// Specifies the default arguments for parsing (non verb mode).
    /// </summary>
    /// <typeparam name="TArguments">The type of the arguments.</typeparam>
    /// <param name="arguments">The arguments.</param>
    /// <param name="argumentsHandler">The arguments handler.</param>
    /// <returns>The arguments.</returns>
    public TArguments WithArguments<TArguments>(TArguments arguments, Func<TArguments, ValueTask<R<TSuccess, ParserError<TError>>>> argumentsHandler)
        where TArguments : IArguments
    {
        this.argumentsAction = new ArgumentsAction<TSuccess, TError>(arguments, x => argumentsHandler((TArguments)x));
        return arguments;
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public ValueTask<R<TSuccess, ParserError<TError>>> ParseAsync(IReadOnlyList<string> arguments)
    {
        return this.ParseAsync(ToMemoryArray(arguments), 0);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public ValueTask<R<TSuccess, ParserError<TError>>> ParseAsync(IReadOnlyList<ReadOnlyMemory<char>> arguments)
    {
        return this.ParseAsync(arguments, 0);
    }

    /// <summary>Parses the specified arguments.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public ValueTask<R<TSuccess, ParserError<TError>>> ParseAsync(string? arguments)
    {
        return this.ParseAsync(arguments, 0);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="startIndex">The argument index at which to start parsing.</param>
    /// <returns>The parser result.</returns>
    public ValueTask<R<TSuccess, ParserError<TError>>> ParseAsync(string? arguments, int startIndex)
    {
        var argumentArray = CommandLineTokenizer.Tokenize(arguments.AsMemory());
        return this.ParseAsync(argumentArray, startIndex);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="startIndex">The start index.</param>
    /// <returns>The parser result.</returns>
    public ValueTask<R<TSuccess, ParserError<TError>>> ParseAsync(IReadOnlyList<ReadOnlyMemory<char>> arguments, int startIndex)
    {
        try
        {
            return this.ParseAndHandle(arguments, startIndex);
        }
        catch (OperationCanceledException exception)
        {
            // As from an async method, the task is canceled.
            return FromExceptionAsync(exception);
        }
        catch (Exception exception)
        {
            // As from an async method, the exception is returned in the task.
            return new ValueTask<R<TSuccess, ParserError<TError>>>(Task.FromException<R<TSuccess, ParserError<TError>>>(exception));
        }
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(IReadOnlyList<string> arguments)
    {
        return this.Parse(ToMemoryArray(arguments), 0);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(IReadOnlyList<ReadOnlyMemory<char>> arguments)
    {
        return this.Parse(arguments, 0);
    }

    /// <summary>Parses the specified arguments.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(string? arguments)
    {
        return this.Parse(arguments, 0);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="startIndex">The argument index at which to start parsing.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(string? arguments, int startIndex)
    {
        var argumentArray = CommandLineTokenizer.Tokenize(arguments.AsMemory());
        return this.Parse(argumentArray, startIndex);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="startIndex">The start index.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(IReadOnlyList<string> arguments, int startIndex)
    {
        return this.Parse(ToMemoryArray(arguments), startIndex);
    }

    /// <summary>
    /// Parses the specified arguments.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="startIndex">The start index.</param>
    /// <returns>The parser result.</returns>
    public R<TSuccess, ParserError<TError>> Parse(IReadOnlyList<ReadOnlyMemory<char>> arguments, int startIndex)
    {
        var parseValueTask = this.ParseAsync(arguments, startIndex);
        if (parseValueTask.IsCompletedSuccessfully)
        {
            return parseValueTask.Result;
        }

        var parseTask = parseValueTask.AsTask();
        parseTask.Wait();
        return parseTask.Result;
    }

    /// <summary>
    /// Creates the help text.
    /// </summary>
    /// <returns>The help text.</returns>
    public string CreateHelpText()
    {
        return CommandLineHelpGenerator.CreateHelpText(this.verbRegistry, this.argumentsAction, this.Settings);
    }

    private static R<TSuccess, ParserError<TError>> CheckResultForHelpRequestedError(
        R<TSuccess, ParserError<TError>> result,
        VerbRegistry<TSuccess, TError> verbRegistry,
        ArgumentsAction<TSuccess, TError>? argumentsAction,
        Settings settings)
    {
        if (!result.IsSuccess)
        {
            if (result.Error.Type == ParserErrorType.HelpRequested)
            {
                return R.Error(new ParserError<TError>(ParserErrorType.HelpRequested, CommandLineHelpGenerator.CreateHelpText(verbRegistry, argumentsAction, settings)));
            }
        }

        return result;
    }

    private static async ValueTask<R<TSuccess, ParserError<TError>>> FromExceptionAsync(OperationCanceledException exception)
    {
        await Task.FromException(exception).ConfigureAwait(false);
        return default!;
    }

    private static ReadOnlyMemory<char>[] ToMemoryArray(IReadOnlyList<string> source)
    {
        // Named source, so that the exception reports the same parameter name as before.
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        var memoryArguments = new ReadOnlyMemory<char>[source.Count];
        for (var index = 0; index < memoryArguments.Length; index++)
        {
            memoryArguments[index] = source[index].AsMemory();
        }

        return memoryArguments;
    }

    private ValueTask<R<TSuccess, ParserError<TError>>> ParseAndHandle(IReadOnlyList<ReadOnlyMemory<char>> arguments, int startIndex)
    {
        if (startIndex < 0)
        {
            return new ValueTask<R<TSuccess, ParserError<TError>>>(R.Error(new ParserError<TError>(ParserErrorType.InvalidStartIndex, $"StartIndex must be greater than 0 (Actual: {startIndex}).")));
        }

        var argumentList = new ArgumentList(arguments, startIndex);
        if (this.verbRegistry.HasVerbs)
        {
            if (argumentList.TryPeek(out var argument))
            {
                VerbRegistry<TSuccess, TError>? currentVerbAction = null;
                IVerbRegistry<TSuccess, TError> currentVerbRegistry = this.verbRegistry;
                while (currentVerbRegistry.TryGetValue(argument, out var verbInfo))
                {
                    currentVerbRegistry = currentVerbAction = verbInfo;
                    if (!argumentList.TryMoveNext(out argument))
                    {
                        break;
                    }
                }

                if (currentVerbAction != null)
                {
                    var verbResult = this.ParseArguments(argumentList, currentVerbAction, currentVerbAction.Verb, currentVerbAction.Handler);
                    return this.CheckCompletedResultForHelpRequestedError(verbResult, currentVerbAction);
                }
            }
        }

        R<TSuccess, ParserError<TError>> result;
        if (this.argumentsAction == null)
        {
            if (this.verbRegistry.HasVerbs)
            {
                if (argumentList.TryPeek(out var firstArgument) && CommandLineArgumentsParser.IsHelpRequest(firstArgument.Span))
                {
                    result = R.Error(new ParserError<TError>(ParserErrorType.HelpRequested, CommandLineArgumentsParser.HelpRequestedText));
                }
                else
                {
                    result = R.Error(new ParserError<TError>(
                        ParserErrorType.ArgumentsNotConfiguredOrUnknownVerb,
                        ArgumentsWereNotConfiguredOrAnUnknownVerbWasUsedText));
                }
            }
            else
            {
                result = R.Error(new ParserError<TError>(
                    ParserErrorType.ArgumentsAndVerbsAreNotConfigured, ArgumentsOrVerbsWereNotConfiguredText));
            }
        }
        else
        {
            var argumentsResult = this.ParseArguments(argumentList, this.argumentsAction, this.argumentsAction.Arguments, this.argumentsAction.Handler);
            return this.CheckCompletedResultForHelpRequestedError(argumentsResult, this.verbRegistry);
        }

        return new ValueTask<R<TSuccess, ParserError<TError>>>(CheckResultForHelpRequestedError(result, this.verbRegistry, this.argumentsAction, this.Settings));
    }

    private ValueTask<R<TSuccess, ParserError<TError>>> CheckCompletedResultForHelpRequestedError(ValueTask<R<TSuccess, ParserError<TError>>> resultTask, VerbRegistry<TSuccess, TError> verbRegistry)
    {
        if (resultTask.IsCompletedSuccessfully)
        {
            return new ValueTask<R<TSuccess, ParserError<TError>>>(CheckResultForHelpRequestedError(resultTask.Result, verbRegistry, this.argumentsAction, this.Settings));
        }

        return this.CheckResultForHelpRequestedErrorAsync(resultTask, verbRegistry);
    }

    private async ValueTask<R<TSuccess, ParserError<TError>>> CheckResultForHelpRequestedErrorAsync(ValueTask<R<TSuccess, ParserError<TError>>> resultTask, VerbRegistry<TSuccess, TError> verbRegistry)
    {
        var result = await resultTask.ConfigureAwait(false);
        return CheckResultForHelpRequestedError(result, verbRegistry, this.argumentsAction, this.Settings);
    }

    private ValueTask<R<TSuccess, ParserError<TError>>> ParseArguments<TArguments>(
        ArgumentList argumentList,
        IArgumentsBuilderProvider argumentsBuilderProvider,
        TArguments argumentsDefinition,
        Func<TArguments, ValueTask<R<TSuccess, ParserError<TError>>>> argumentsHandler)
        where TArguments : IArguments
    {
        var argumentsBuilder = argumentsBuilderProvider.Builder;
        argumentsBuilder.CultureInfo = this.Settings.CultureInfo;
        argumentsBuilder.Separators = this.Settings.Separators;
        argumentsBuilder.PrepareBuilder(argumentsDefinition, true);

        var result = this.commandLineArgumentsParser.Parse(argumentsBuilder, this.Settings, argumentList, false);
        if (!result)
        {
            return result.Map(default(TSuccess)!, parserError => new ParserError<TError>(parserError));
        }

        return argumentsHandler(argumentsDefinition);
    }
}