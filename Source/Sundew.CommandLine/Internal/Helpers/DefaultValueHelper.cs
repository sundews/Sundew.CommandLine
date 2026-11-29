// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultValueHelper.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Helpers;

using System;
using System.Globalization;

internal static class DefaultValueHelper
{
    /// <summary>
    /// Restores the default of an argument.
    /// </summary>
    /// <param name="argumentInfo">The argument info.</param>
    /// <param name="deserialize">The deserialize function of the argument.</param>
    /// <param name="defaultValue">The default as serialized while the argument was configured.</param>
    /// <param name="hasBeenSet">Whether the last parse set the argument.</param>
    /// <param name="cultureInfo">The culture info.</param>
    /// <returns>The error, if the argument was set and its default could not be restored, otherwise <c>null</c>.</returns>
    public static SerializationException? Reset(IArgumentInfo argumentInfo, Deserialize deserialize, string defaultValue, bool hasBeenSet, CultureInfo cultureInfo)
    {
        try
        {
            deserialize(defaultValue.AsSpan(), cultureInfo);
            return null;
        }
        catch (Exception) when (!hasBeenSet)
        {
            // Nothing was parsed into the argument since it was configured or reset, so it still has its default.
            return null;
        }
        catch (Exception e)
        {
            return new SerializationException(
                argumentInfo,
                string.Format(cultureInfo, Constants.DefaultValueResetErrorFormat, argumentInfo.Usage, defaultValue),
                e);
        }
    }
}