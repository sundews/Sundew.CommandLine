// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IResettable.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

/// <summary>
/// An argument whose default is restored by deserializing the text its serializer produced while it was configured.
/// </summary>
internal interface IResettable
{
    /// <summary>
    /// Gets the error of the last reset, if the default could not be restored and the argument has not been set since.
    /// </summary>
    SerializationException? ResetError { get; }
}