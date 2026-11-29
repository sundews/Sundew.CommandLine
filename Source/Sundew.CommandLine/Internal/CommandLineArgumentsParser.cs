// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CommandLineArgumentsParser.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections.Generic;
using System.Text;
using Sundew.Base;
using Sundew.Base.Text;

internal class CommandLineArgumentsParser
{
    internal const string HelpRequestedText = "Help requested";

    public RoE<ParserError> Parse(
        ArgumentsBuilder argumentsBuilder,
        Settings settings,
        ArgumentList argumentList,
        bool isNested)
    {
        try
        {
            argumentsBuilder.CultureInfo = settings.CultureInfo;
            argumentsBuilder.Separators = settings.Separators;
            var valueIndex = 0;
            var hasConsumedArguments = false;
            foreach (var argumentMemory in argumentList)
            {
                var argument = argumentMemory.Span;
                if (!argument.IsEmpty && argument[0] == Constants.ArgumentStartCharacter)
                {
                    var actualArgument = argumentMemory;
                    var argumentValueSeparatorIndex = argument.IndexOfAny(argumentsBuilder.ValueSeparators.AsSpan());
                    if (argumentValueSeparatorIndex > -1)
                    {
                        argumentValueSeparatorIndex++;
                        actualArgument = argumentMemory.Slice(0, argumentValueSeparatorIndex);
                    }

                    if (argumentsBuilder.Options.TryGet(actualArgument, out var option))
                    {
                        argumentsBuilder.RequiredArguments.Remove(option);
                        if (option.Owner != null)
                        {
                            argumentsBuilder.RequiredArguments.Remove(option.Owner);
                        }

                        ReadOnlySpan<char> argumentValue = null;
                        if (argumentValueSeparatorIndex > -1)
                        {
                            argumentValue = RemoveValueEscapeIfNeeded(argument.Slice(argumentValueSeparatorIndex));
                        }
                        else if (argumentList.TryMoveNext(out var nextArgument))
                        {
                            argumentValue = RemoveValueEscapeIfNeeded(nextArgument.Span);
                        }
                        else
                        {
                            return R.Error(new ParserError(
                                ParserErrorType.OptionArgumentMissing,
                                string.Format(settings.CultureInfo, Constants.OptionArgumentMissingFormat, option.Usage)));
                        }

                        var deserializedResult = option.DeserializeFrom(this, argumentList, argumentValue, settings);
                        if (!deserializedResult)
                        {
                            return deserializedResult;
                        }

                        hasConsumedArguments = true;
                    }
                    else if (argumentsBuilder.Switches.TryGet(argumentMemory, out var @switch))
                    {
                        @switch.Set();
                        if (@switch.Owner != null)
                        {
                            argumentsBuilder.RequiredArguments.Remove(@switch.Owner);
                        }

                        hasConsumedArguments = true;
                    }
                    else if (isNested && hasConsumedArguments && !(argumentsBuilder.RequiredArguments.Count > 0 && IsHelpRequest(argument)))
                    {
                        // The outer arguments may define a help token as an option or switch, otherwise they report the help request.
                        return ReturnToOuterArguments(argumentsBuilder, argumentList);
                    }
                    else if (IsHelpRequest(argument))
                    {
                        return R.Error(new ParserError(ParserErrorType.HelpRequested, HelpRequestedText));
                    }
                    else
                    {
                        return R.Error(new ParserError(
                            ParserErrorType.UnknownOption,
                            string.Format(settings.CultureInfo, Constants.UnknownOptionFormat, argument.ToString())));
                    }
                }
                else if (isNested && hasConsumedArguments && !argumentsBuilder.Values.CanDeserialize(valueIndex))
                {
                    if (argumentsBuilder.RequiredArguments.Count > 0 && IsHelpRequest(argument))
                    {
                        // A help request wins over the missing nested arguments.
                        return R.Error(new ParserError(ParserErrorType.HelpRequested, HelpRequestedText));
                    }

                    return ReturnToOuterArguments(argumentsBuilder, argumentList);
                }
                else if (valueIndex == 0 && IsHelpRequest(argument))
                {
                    // Once a value has been given, a positional "?" is a value, so that generated command lines parse back.
                    return R.Error(new ParserError(ParserErrorType.HelpRequested, HelpRequestedText));
                }
                else if (argumentsBuilder.Values.CanDeserialize(valueIndex))
                {
                    var valueResult = argumentsBuilder.Values.DeserializeFrom(argumentsBuilder, argument, ref valueIndex, settings);
                    if (!valueResult)
                    {
                        return valueResult;
                    }

                    hasConsumedArguments = true;
                }
                else if (argumentsBuilder.Values.HasValues)
                {
                    return R.Error(new ParserError(
                        ParserErrorType.TooManyValues,
                        string.Format(settings.CultureInfo, Constants.TooManyValuesFormat, argument.ToString())));
                }
                else
                {
                    return R.Error(new ParserError(ParserErrorType.UnknownVerb, argument.IsEmpty ? Constants.Empty : argument.ToString()));
                }
            }
        }
        catch (SerializationException e)
        {
            return R.Error(new ParserError(e));
        }

        if (argumentsBuilder.RequiredArguments.Count > 0)
        {
            return CreateRequiredOptionMissingResult(argumentsBuilder);
        }

        if (argumentsBuilder.GetResetError() is { } resetError)
        {
            return R.Error(new ParserError(resetError));
        }

        return R.Success();
    }

    internal static ReadOnlySpan<char> RemoveValueEscapeIfNeeded(ReadOnlySpan<char> span)
    {
        if (!span.IsEmpty && span.Length > 1 && span[0] == Constants.EscapeArgumentStartCharacter)
        {
            var secondCharacter = span[1];
            if (secondCharacter == Constants.ArgumentStartCharacter || secondCharacter == Constants.EscapeArgumentStartCharacter)
            {
                return span.Slice(1);
            }
        }

        return span;
    }

    internal static bool IsHelpRequest(ReadOnlySpan<char> argument)
    {
        foreach (var helpRequestText in Constants.HelpRequestTexts)
        {
            if (argument.SequenceEqual(helpRequestText.Span))
            {
                return true;
            }
        }

        return false;
    }

    private static RoE<ParserError> ReturnToOuterArguments(ArgumentsBuilder argumentsBuilder, ArgumentList argumentList)
    {
        argumentList.MoveBack();
        if (argumentsBuilder.RequiredArguments.Count > 0)
        {
            return CreateRequiredOptionMissingResult(argumentsBuilder);
        }

        return R.Success();
    }

    private static RoE<ParserError> CreateRequiredOptionMissingResult(ArgumentsBuilder argumentsBuilder)
    {
        return R.Error(
            new ParserError(
                ParserErrorType.RequiredArgumentMissing,
                GetMissingArguments(argumentsBuilder.RequiredArguments)));
    }

    private static string GetMissingArguments(List<IArgumentMissingInfo> requiredArguments)
    {
        if (requiredArguments.Count == 0)
        {
            return string.Empty;
        }

        var stringBuilder = new StringBuilder();
        foreach (var requiredArgumentInfo in requiredArguments)
        {
            requiredArgumentInfo.AppendMissingArgumentsHint(stringBuilder);
        }

        return stringBuilder.ToString(Environment.NewLine);
    }
}