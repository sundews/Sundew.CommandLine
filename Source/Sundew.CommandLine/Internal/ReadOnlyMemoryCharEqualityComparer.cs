// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReadOnlyMemoryCharEqualityComparer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections.Generic;

internal class ReadOnlyMemoryCharEqualityComparer : IEqualityComparer<ReadOnlyMemory<char>>
{
    public static ReadOnlyMemoryCharEqualityComparer Instance { get; } = new ReadOnlyMemoryCharEqualityComparer();

    public bool Equals(ReadOnlyMemory<char> x, ReadOnlyMemory<char> y)
    {
        return x.Span.SequenceEqual(y.Span);
    }

    public int GetHashCode(ReadOnlyMemory<char> obj)
    {
        var hashCode = 17;
        foreach (var character in obj.Span)
        {
            hashCode = unchecked((hashCode * 31) + character);
        }

        return hashCode;
    }
}