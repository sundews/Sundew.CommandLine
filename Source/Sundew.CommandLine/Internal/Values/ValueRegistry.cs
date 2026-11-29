// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueRegistry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Values;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sundew.Base;
using Sundew.CommandLine.Internal.Helpers;

internal class ValueRegistry : IEnumerable<IValue>
{
    private const string CannotAddARequiredValueAfterAnOptionalValueText = "Cannot add a required value after an optional value.";
    private const string CannotAddAnythingAfterAListOfValuesText = "Cannot add anything after a list of values.";
    private readonly List<IValue> values = new();

    public bool HasValues => this.values.Count > 0;

    public void Add(IValue value)
    {
        if (this.values.Count > 0)
        {
            var lastValue = this.values[this.values.Count - 1];
            if (!lastValue.IsRequired && value.IsRequired)
            {
                throw new ArgumentsBuilderException(CannotAddARequiredValueAfterAnOptionalValueText);
            }

            if (lastValue.IsList)
            {
                throw new ArgumentsBuilderException(CannotAddAnythingAfterAListOfValuesText);
            }
        }

        this.values.Add(value);
    }

    /// <summary>
    /// Determines whether another value can be deserialized.
    /// </summary>
    /// <param name="valueIndex">The number of values deserialized so far in the current parse.</param>
    /// <returns><c>true</c>, if a value is left or the last value is a list, otherwise <c>false</c>.</returns>
    public bool CanDeserialize(int valueIndex)
    {
        return valueIndex < this.values.Count || (valueIndex > 0 && valueIndex == this.values.Count && this.values[valueIndex - 1].IsList);
    }

    /// <summary>
    /// Deserializes a single positional argument into the next value.
    /// A list value is always the last value, so once it has received its first argument, <paramref name="valueIndex"/> equals the number of values and the remaining arguments are added to it.
    /// </summary>
    /// <param name="argumentsBuilder">The arguments builder.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="valueIndex">The number of values deserialized so far in the current parse.</param>
    /// <param name="settings">The settings.</param>
    /// <returns>The result.</returns>
    public RoE<ParserError> DeserializeFrom(ArgumentsBuilder argumentsBuilder, ReadOnlySpan<char> argument, ref int valueIndex, Settings settings)
    {
        if (!this.CanDeserialize(valueIndex))
        {
            return R.Error(new ParserError(
                ParserErrorType.TooManyValues,
                string.Format(settings.CultureInfo, Constants.TooManyValuesFormat, argument.ToString())));
        }

        var isFirstArgument = valueIndex < this.values.Count;
        var value = isFirstArgument ? this.values[valueIndex] : this.values[valueIndex - 1];
        var result = value.DeserializeFrom(CommandLineArgumentsParser.RemoveValueEscapeIfNeeded(argument), isFirstArgument, settings);
        if (!result)
        {
            return result;
        }

        argumentsBuilder.RequiredArguments.Remove(value);
        if (isFirstArgument)
        {
            valueIndex++;
        }

        return result;
    }

    public RoE<GeneratorError> SerializeTo(StringBuilder stringBuilder, Settings settings)
    {
        RoE<GeneratorError> result = R.Success();
        foreach (var value in this.values)
        {
            result = value.SerializeTo(stringBuilder, settings);
            if (!result)
            {
                return result;
            }

            stringBuilder.Append(Constants.SpaceCharacter);
        }

        return result;
    }

    public void AppendHelpText(StringBuilder stringBuilder, TextSizes textSizes, int indent, bool isForVerb, Settings settings)
    {
        foreach (var value in this.values)
        {
            HelpTextHelper.AppendHelpText(stringBuilder, value, textSizes, indent, isForVerb, settings);
        }
    }

    public List<IValue>.Enumerator GetEnumerator()
    {
        return this.values.GetEnumerator();
    }

    IEnumerator<IValue> IEnumerable<IValue>.GetEnumerator()
    {
        return this.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }

    public void ResetToDefault(CultureInfo cultureInfo)
    {
        foreach (var value in this.values)
        {
            value.ResetToDefault(cultureInfo);
        }
    }
}