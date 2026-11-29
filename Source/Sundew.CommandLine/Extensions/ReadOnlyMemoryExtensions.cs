// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReadOnlyMemoryExtensions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Extensions;

using System;
using System.Collections.Generic;
using Sundew.CommandLine.Internal;

/// <summary>
/// Extends the ReadOnlyMemory of char with Command Line parsing.
/// </summary>
public static class ReadOnlyMemoryExtensions
{
    /// <summary>
    /// Parses the command line arguments.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>The arguments.</returns>
    public static IEnumerable<ReadOnlyMemory<char>> ParseCommandLineArguments(this ReadOnlyMemory<char> input)
    {
        var tokenizer = new CommandLineTokenizer(input);
        while (tokenizer.TryGetNext(out var argument))
        {
            yield return argument;
        }
    }
}