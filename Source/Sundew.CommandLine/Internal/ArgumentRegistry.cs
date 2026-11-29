// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentRegistry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections;
using System.Collections.Generic;

internal sealed class ArgumentRegistry<TValue> : IEnumerable<TValue>
    where TValue : class
{
    private readonly Dictionary<ReadOnlyMemory<char>, TValue> dictionary;

    public ArgumentRegistry(Dictionary<ReadOnlyMemory<char>, TValue> dictionary)
    {
        this.dictionary = dictionary;
    }

    public bool TryGet(ReadOnlyMemory<char> key, out TValue value)
    {
        return this.dictionary.TryGetValue(key, out value);
    }

    public Enumerator GetEnumerator()
    {
        return new Enumerator(this.dictionary.Values.GetEnumerator());
    }

    IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator()
    {
        return this.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }

    /// <summary>
    /// Enumerates each argument once in the order they were added.
    /// An argument is added under its name and its alias right after each other and nothing is removed, so skipping a value that repeats the previous one removes the duplicates.
    /// </summary>
    public struct Enumerator : IEnumerator<TValue>
    {
        private Dictionary<ReadOnlyMemory<char>, TValue>.ValueCollection.Enumerator enumerator;
        private TValue? current;

        public Enumerator(Dictionary<ReadOnlyMemory<char>, TValue>.ValueCollection.Enumerator enumerator)
        {
            this.enumerator = enumerator;
            this.current = null;
        }

        public TValue Current => this.current!;

        object IEnumerator.Current => this.Current;

        public bool MoveNext()
        {
            while (this.enumerator.MoveNext())
            {
                var value = this.enumerator.Current;
                if (!ReferenceEquals(value, this.current))
                {
                    this.current = value;
                    return true;
                }
            }

            return false;
        }

        public void Reset()
        {
            throw new NotSupportedException();
        }

        public void Dispose()
        {
            this.enumerator.Dispose();
        }
    }
}