// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StringExtensions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Extensions;

using System.Globalization;

internal static class StringExtensions
{
    public static string Uncapitalize(this string input, CultureInfo cultureInfo)
    {
        if (string.IsNullOrEmpty(input) || char.IsLower(input[0]))
        {
            return input;
        }

        var characters = input.ToCharArray();
        characters[0] = cultureInfo.TextInfo.ToLower(characters[0]);
        return new string(characters);
    }
}