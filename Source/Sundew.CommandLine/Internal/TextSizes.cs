// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextSizes.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

internal ref struct TextSizes
{
    // Fields rather than properties: the help text reads them often and each accessor would otherwise be JIT compiled at start-up.
    public int VerbNameMaxLength;

    public int NameMaxLength;

    public int AliasMaxLength;

    public int HelpTextMaxLength;

    public int ValuesMaxLength;
}