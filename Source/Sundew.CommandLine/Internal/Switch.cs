// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Switch.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sundew.CommandLine.Internal.Helpers;

internal sealed class Switch : INamedArgumentInfo, IArgumentHelpInfo
{
    private readonly Action<bool> setValue;

    public Switch(string? name, string alias, bool isSet, Action<bool> setValue, string helpText, int index, IArgumentMissingInfo? owner)
    {
        this.Name = name;
        this.Alias = alias;
        this.DefaultValue = this.IsSet = isSet;
        this.setValue = setValue;
        this.Index = index;
        this.Owner = owner;
        this.HelpLines = HelpTextHelper.GetHelpLines(helpText);
        this.Usage = HelpTextHelper.GetUsage(name, alias);
    }

    public string? Name { get; }

    public string Alias { get; }

    public Separators Separators => default;

    public string Usage { get; }

    public IReadOnlyList<string> HelpLines { get; }

    public bool IsNesting => false;

    public bool IsChoice => this.Owner != null;

    public bool IsSet { get; private set; }

    public bool DefaultValue { get; }

    public bool IsRequired => false;

    public int Index { get; }

    public IArgumentMissingInfo? Owner { get; }

    public void ResetToDefault(CultureInfo cultureInfo)
    {
        this.IsSet = this.DefaultValue;
        this.setValue(this.DefaultValue);
    }

    public void Set()
    {
        try
        {
            this.IsSet = true;
            this.setValue(true);
        }
        catch (Exception e)
        {
            throw new SerializationException(this, Constants.ArgumentDeserializationErrorFormat, e);
        }
    }

    public void SerializeTo(StringBuilder stringBuilder, bool useAliases)
    {
        SerializationHelper.AppendNameOrAlias(stringBuilder, this.Name, this.Alias, useAliases);
    }

    public void AppendHelpText(StringBuilder stringBuilder, Settings settings, int indent, TextSizes textSizes, bool isForVerb, bool isForNested)
    {
        var additionalIndent = isForVerb ? 1 : 0;
        additionalIndent += this.IsChoice ? 1 : 0;
        var indentation = HelpTextHelper.GetIndentation(indent) + additionalIndent + 1;
        stringBuilder.Append(Constants.SpaceCharacter);
        var startIndex = stringBuilder.Length;
        if (this.Name != null)
        {
            stringBuilder.Append(Constants.SpaceCharacter, indentation);
            stringBuilder.Append(Constants.ArgumentStartCharacter);
            stringBuilder.Append(this.Name);
        }

        HelpTextHelper.AppendPadding(stringBuilder, startIndex, textSizes.NameMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        startIndex = stringBuilder.Length;
        if (this.Alias != null)
        {
            stringBuilder.Append(Constants.DoubleDashText);
            stringBuilder.Append(this.Alias);
        }

        HelpTextHelper.AppendPadding(stringBuilder, startIndex, textSizes.AliasMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        stringBuilder.Append(this.HelpLines[0]);
        for (int i = 1; i < this.HelpLines.Count; i++)
        {
            stringBuilder.AppendLine();
            HelpTextHelper.AppendContinuationIndentation(stringBuilder, indentation, textSizes.NameMaxLength);
            HelpTextHelper.AppendAligned(stringBuilder, string.Empty, -textSizes.AliasMaxLength);
            stringBuilder.Append(Constants.SpaceCharacter, Constants.HelpSeparator.Length);
            stringBuilder.Append(this.HelpLines[i]);
        }

        stringBuilder.AppendLine();
    }
}