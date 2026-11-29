// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumSerializer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Enums;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sundew.Base;

internal class EnumSerializer<TEnum>
    where TEnum : Enum
{
    private const string EnumValueSeparator = ", ";
    private const string DuplicateKeyFormat = "An item with the same key has already been added. Key: {0}";
    private const string KeyNotFoundFormat = "The given key '{0}' was not present in the dictionary.";

    // The names are kept in arrays and searched linearly: command line enums are small, and a Dictionary keyed by a value type
    // costs about 75 JIT-compiled methods per enum type at start-up.
    private readonly TEnum[] enumOptions;
    private readonly string[] fullNames;
    private readonly ReadOnlyMemory<char>[] names;
    private readonly TEnum[] nameValues;
    private readonly string[] possibleValues;
    private int nameCount;

    public EnumSerializer(IEnumerable<TEnum> enumOptions)
    {
        var actualEnumOptions = enumOptions as TEnum[] ?? enumOptions.ToArray();
        this.enumOptions = new TEnum[actualEnumOptions.Length];
        this.fullNames = new string[actualEnumOptions.Length];
        this.names = new ReadOnlyMemory<char>[actualEnumOptions.Length * 2];
        this.nameValues = new TEnum[actualEnumOptions.Length * 2];
        var shortNameLengths = new int[actualEnumOptions.Length];
        for (var index = 0; index < actualEnumOptions.Length; index++)
        {
            var enumOption = actualEnumOptions[index];
            var fullName = GetFullName(Enum.GetName(typeof(TEnum), enumOption));
            var fullNameMemory = fullName.AsMemory();
            this.AddName(fullNameMemory, enumOption);
            this.enumOptions[index] = enumOption;
            this.fullNames[index] = fullName;
            var shortName = fullNameMemory.Slice(0, 1);
            if (this.TryGetValue(shortName.Span, out _))
            {
                if (fullName.Length > 6)
                {
                    var dashIndex = fullName.IndexOf('-');
                    if (dashIndex > -1)
                    {
                        shortName = fullNameMemory.Slice(0, dashIndex);
                    }
                }
            }

            if (!this.TryGetValue(shortName.Span, out _))
            {
                this.AddName(shortName, enumOption);
                shortNameLengths[index] = shortName.Length;
            }
        }

        var stringBuilder = new StringBuilder();
        this.possibleValues = new string[actualEnumOptions.Length + 1];
        for (var index = 0; index < actualEnumOptions.Length; index++)
        {
            var name = this.fullNames[index];
            var shortNameLength = shortNameLengths[index];
            if (shortNameLength > 0)
            {
                name = $"[{name.Substring(0, shortNameLength)}]{name.Substring(shortNameLength, name.Length - shortNameLength)}";
            }

            this.possibleValues[index + 1] = name;
            stringBuilder.Append(name);
            stringBuilder.Append(EnumValueSeparator);
        }

        this.possibleValues[0] = stringBuilder.ToString(0, stringBuilder.Length - EnumValueSeparator.Length);
    }

    public ReadOnlySpan<char> Serialize(TEnum enumOption)
    {
        for (var index = 0; index < this.enumOptions.Length; index++)
        {
            if (EqualityComparer<TEnum>.Default.Equals(this.enumOptions[index], enumOption))
            {
                return this.fullNames[index].AsSpan();
            }
        }

        throw new KeyNotFoundException(string.Format(KeyNotFoundFormat, enumOption));
    }

    public TEnum Deserialize(ReadOnlySpan<char> value)
    {
        var valueAsString = value.ToString();
        if (this.TryGetValue(value, out var enumValue) || valueAsString.TryParseEnum<TEnum>(out enumValue, true))
        {
            return enumValue;
        }

        throw new ArgumentException($"{valueAsString} didn't match a value in enum type {typeof(TEnum)}");
    }

    public string[] GetAllValues()
    {
        return this.possibleValues;
    }

    private static string GetFullName(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new InvalidOperationException("Sequence contains no elements");
        }

        var stringBuilder = new StringBuilder(name!.Length + 4);
        stringBuilder.Append(char.ToLowerInvariant(name[0]));
        for (var index = 1; index < name.Length; index++)
        {
            var character = name[index];
            if (char.IsUpper(character))
            {
                stringBuilder.Append('-');
                stringBuilder.Append(char.ToLowerInvariant(character));
            }
            else
            {
                stringBuilder.Append(character);
            }
        }

        return stringBuilder.ToString();
    }

    private void AddName(ReadOnlyMemory<char> name, TEnum enumOption)
    {
        if (this.TryGetValue(name.Span, out _))
        {
            throw new ArgumentException(string.Format(DuplicateKeyFormat, name));
        }

        this.names[this.nameCount] = name;
        this.nameValues[this.nameCount] = enumOption;
        this.nameCount++;
    }

    private bool TryGetValue(ReadOnlySpan<char> name, out TEnum enumOption)
    {
        for (var index = 0; index < this.nameCount; index++)
        {
            if (this.names[index].Span.SequenceEqual(name))
            {
                enumOption = this.nameValues[index];
                return true;
            }
        }

        enumOption = default!;
        return false;
    }
}