// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CommandLineTokenizer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using Sundew.Base.Memory;

/// <summary>
/// Splits a command line into arguments.
/// An argument is a slice of the input, unless characters were left out in the middle of it (quotes, escapes or repeated spaces), then it is a copy.
/// </summary>
internal struct CommandLineTokenizer
{
    private const char DoubleQuote = '\"';
    private const char Slash = '\\';
    private const char Space = ' ';
    private readonly ReadOnlyMemory<char> input;
    private int index;
    private bool isInQuote;
    private bool isInEscape;
    private bool previousWasSpace;
    private bool isDone;

    public CommandLineTokenizer(ReadOnlyMemory<char> input)
    {
        this.input = input;
        this.index = 0;
        this.isInQuote = false;
        this.isInEscape = false;
        this.previousWasSpace = false;
        this.isDone = input.IsEmpty;
    }

    public static ReadOnlyMemory<char>[] Tokenize(ReadOnlyMemory<char> input)
    {
        var count = 0;
        var countingTokenizer = new CommandLineTokenizer(input);
        while (countingTokenizer.TryGetNext(false, out _))
        {
            count++;
        }

        var arguments = new ReadOnlyMemory<char>[count];
        var tokenizer = new CommandLineTokenizer(input);
        for (var argumentIndex = 0; argumentIndex < arguments.Length; argumentIndex++)
        {
            tokenizer.TryGetNext(true, out arguments[argumentIndex]);
        }

        return arguments;
    }

    public bool TryGetNext(out ReadOnlyMemory<char> argument)
    {
        return this.TryGetNext(true, out argument);
    }

    private static void Append(ref char[]? buffer, ref int bufferLength, ReadOnlySpan<char> characters)
    {
        if (buffer == null)
        {
            buffer = new char[characters.Length * 2];
        }
        else if (bufferLength + characters.Length > buffer.Length)
        {
            Array.Resize(ref buffer, (bufferLength + characters.Length) * 2);
        }

        characters.CopyTo(buffer.AsSpan(bufferLength));
        bufferLength += characters.Length;
    }

    private bool TryGetNext(bool isMaterializing, out ReadOnlyMemory<char> argument)
    {
        if (this.isDone)
        {
            argument = default;
            return false;
        }

        var span = this.input.Span;
        var sliceStart = -1;
        var sliceLength = 0;
        var hasLeftOutCharacters = false;
        char[]? buffer = null;
        var bufferLength = 0;
        while (this.index < span.Length)
        {
            var characterIndex = this.index++;
            switch (this.GetSplitAction(span, characterIndex))
            {
                case SplitAction.Include:
                    if (sliceStart == -1)
                    {
                        sliceStart = characterIndex;
                        sliceLength = 1;
                    }
                    else if (hasLeftOutCharacters)
                    {
                        if (isMaterializing)
                        {
                            Append(ref buffer, ref bufferLength, span.Slice(sliceStart, sliceLength));
                        }

                        sliceStart = characterIndex;
                        sliceLength = 1;
                        hasLeftOutCharacters = false;
                    }
                    else
                    {
                        sliceLength++;
                    }

                    break;
                case SplitAction.Ignore:
                    hasLeftOutCharacters = sliceStart != -1;
                    break;
                default:
                    argument = this.GetArgument(sliceStart, sliceLength, buffer, bufferLength);
                    return true;
            }
        }

        this.isDone = true;
        argument = this.GetArgument(sliceStart, sliceLength, buffer, bufferLength);
        return true;
    }

    private ReadOnlyMemory<char> GetArgument(int sliceStart, int sliceLength, char[]? buffer, int bufferLength)
    {
        if (buffer == null)
        {
            return sliceStart == -1 ? ReadOnlyMemory<char>.Empty : this.input.Slice(sliceStart, sliceLength);
        }

        Append(ref buffer, ref bufferLength, this.input.Span.Slice(sliceStart, sliceLength));
        return new ReadOnlyMemory<char>(buffer, 0, bufferLength);
    }

    private SplitAction GetSplitAction(ReadOnlySpan<char> span, int characterIndex)
    {
        var actualIsInEscape = this.isInEscape;
        var actualPreviousWasSpace = this.previousWasSpace;
        this.isInEscape = false;
        this.previousWasSpace = false;
        switch (span[characterIndex])
        {
            case Slash:
                var nextIndex = characterIndex + 1;
                if (nextIndex < span.Length && span[nextIndex] == DoubleQuote)
                {
                    this.isInEscape = true;
                    return SplitAction.Ignore;
                }

                return SplitAction.Include;
            case DoubleQuote:
                if (!actualIsInEscape)
                {
                    this.isInQuote = !this.isInQuote;
                }

                return actualIsInEscape ? SplitAction.Include : SplitAction.Ignore;
            case Space:
                this.previousWasSpace = true;
                if (actualIsInEscape)
                {
                    this.isInQuote = false;
                    return SplitAction.Split;
                }

                if (actualPreviousWasSpace)
                {
                    return SplitAction.Ignore;
                }

                return this.isInQuote ? SplitAction.Include : SplitAction.Split;
            default:
                return SplitAction.Include;
        }
    }
}