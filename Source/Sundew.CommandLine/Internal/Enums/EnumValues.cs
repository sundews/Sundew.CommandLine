// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumValues.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Enums;

using System;

internal static class EnumValues
{
    /// <summary>
    /// Gets the values of <typeparamref name="TEnum"/>, like Enum.GetValues(typeof(TEnum)), but without creating an array of the enum type at run time,
    /// which native AOT cannot do (IL3050). GetNames returns one name per field in the same order as GetValues, so parsing the names gives the same values.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <returns>The values.</returns>
    public static TEnum[] Get<TEnum>()
        where TEnum : Enum
    {
        var enumType = typeof(TEnum);
        var names = Enum.GetNames(enumType);
        var values = new TEnum[names.Length];
        for (var index = 0; index < names.Length; index++)
        {
            values[index] = (TEnum)Enum.Parse(enumType, names[index]);
        }

        return values;
    }
}
