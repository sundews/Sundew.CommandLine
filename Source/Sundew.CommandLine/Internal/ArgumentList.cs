// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentList.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

internal sealed class ArgumentList
{
    private readonly IReadOnlyList<ReadOnlyMemory<char>> arguments;
    private int index;

    public ArgumentList(IReadOnlyList<ReadOnlyMemory<char>> arguments, int index)
    {
        this.arguments = arguments;
        this.index = index;
    }

    public bool TryPeek([MaybeNullWhen(false), NotNullWhen(true)] out ReadOnlyMemory<char> argument)
    {
        if (this.index < this.arguments.Count)
        {
            argument = this.arguments[this.index];
            return true;
        }

        argument = default!;
        return false;
    }

    public bool TryMoveNext([MaybeNullWhen(false), NotNullWhen(true)] out ReadOnlyMemory<char> argument)
    {
        this.index++;
        if (this.index < this.arguments.Count)
        {
            argument = this.arguments[this.index];
            return true;
        }

        argument = default!;
        return false;
    }

    public void MoveBack()
    {
        this.index--;
    }

    public Enumerator GetEnumerator()
    {
        return new Enumerator(this);
    }

    /// <summary>
    /// Enumerates the arguments from the current index and advances the shared index, so that options can consume the arguments that follow them.
    /// </summary>
    public struct Enumerator
    {
        private readonly ArgumentList argumentList;
        private bool isStarted;
        private ReadOnlyMemory<char> current;

        public Enumerator(ArgumentList argumentList)
        {
            this.argumentList = argumentList;
            this.isStarted = false;
            this.current = default;
        }

        public ReadOnlyMemory<char> Current => this.current;

        public bool MoveNext()
        {
            if (this.isStarted)
            {
                this.argumentList.index++;
            }
            else
            {
                this.isStarted = true;
            }

            if (this.argumentList.index < this.argumentList.arguments.Count)
            {
                this.current = this.argumentList.arguments[this.argumentList.index];
                return true;
            }

            return false;
        }
    }
}