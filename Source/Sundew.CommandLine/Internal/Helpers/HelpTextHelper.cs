// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpTextHelper.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Helpers;

using System;
using System.Text;
using Sundew.Base.Text;

internal static class HelpTextHelper
{
    private const string UsageNameEndText = "/";
    private const string UsageAliasStartText = "/--";

    public static void AppendHelpText(
        StringBuilder stringBuilder,
        Settings settings,
        IOption option,
        int indent,
        int nameMaxLength,
        int aliasMaxLength,
        int helpTextMaxLength,
        bool isForVerb,
        bool isForNested)
    {
        var additionalIndentation = option.IsChoice ? 1 : 0;
        additionalIndentation += isForVerb ? 1 : 0;

        var indentation = GetIndentation(indent) + additionalIndentation + 1;
        var separators = option.Separators;
        stringBuilder.Append(Constants.SpaceCharacter);
        var startIndex = stringBuilder.Length;
        stringBuilder.Append(Constants.SpaceCharacter, indentation);
        if (option.Name != null)
        {
            stringBuilder.Append(Constants.ArgumentStartCharacter);
            stringBuilder.Append(option.Name);
            if (separators.NameSeparator != Constants.SpaceCharacter)
            {
                stringBuilder.Append(separators.NameSeparator);
            }
        }

        AppendPadding(stringBuilder, startIndex, nameMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        startIndex = stringBuilder.Length;
        stringBuilder.Append(Constants.DoubleDashText);
        stringBuilder.Append(option.Alias);
        if (separators.AliasSeparator != Constants.SpaceCharacter)
        {
            stringBuilder.Append(separators.AliasSeparator);
        }

        AppendPadding(stringBuilder, startIndex, aliasMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        var helpLines = option.HelpLines;
        AppendAligned(stringBuilder, helpLines[0], -helpTextMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        option.AppendDefaultText(stringBuilder, settings, isForNested);
        stringBuilder.AppendLine();
        for (int i = 1; i < helpLines.Count; i++)
        {
            AppendContinuationIndentation(stringBuilder, indentation, nameMaxLength);
            AppendAligned(stringBuilder, string.Empty, -aliasMaxLength);
            stringBuilder.Append(Constants.SpaceCharacter, Constants.HelpSeparator.Length);
            stringBuilder.AppendLine(helpLines[i]);
        }
    }

    public static void AppendHelpText(StringBuilder stringBuilder, IValue value, TextSizes textSizes, int indent, bool isForVerb, Settings settings)
    {
        var additionalIndentation = isForVerb ? 1 : 0;
        var indentation = GetIndentation(indent) + additionalIndentation + 1;
        stringBuilder.Append(Constants.SpaceCharacter);
        var startIndex = stringBuilder.Length;
        stringBuilder.Append(Constants.SpaceCharacter, indentation);
        stringBuilder.Append(Constants.LessThanText);
        stringBuilder.Append(value.Name);
        stringBuilder.Append(Constants.GreaterThanText);
        AppendPadding(stringBuilder, startIndex, textSizes.ValuesMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        var helpLines = value.HelpLines;
        AppendAligned(stringBuilder, helpLines[0], -textSizes.HelpTextMaxLength);
        stringBuilder.Append(Constants.HelpSeparator);
        AppendDefaultOrRequiredText(stringBuilder, value, settings);
        stringBuilder.AppendLine();
        for (int i = 1; i < helpLines.Count; i++)
        {
            AppendContinuationIndentation(stringBuilder, indentation, textSizes.ValuesMaxLength);
            stringBuilder.AppendLine(helpLines[i]);
        }
    }

    /// <summary>
    /// Appends the indentation that starts a continued help line: a space, the indentation padded to the column width and the space in place of the help separator.
    /// </summary>
    /// <param name="stringBuilder">The string builder.</param>
    /// <param name="indentation">The indentation.</param>
    /// <param name="width">The column width.</param>
    public static void AppendContinuationIndentation(StringBuilder stringBuilder, int indentation, int width)
    {
        stringBuilder.Append(Constants.SpaceCharacter);
        var startIndex = stringBuilder.Length;
        stringBuilder.Append(Constants.SpaceCharacter, indentation);
        AppendPadding(stringBuilder, startIndex, width);
        stringBuilder.Append(Constants.SpaceCharacter, Constants.HelpSeparator.Length);
    }

    /// <summary>
    /// Appends the value aligned like the composite format item {0,alignment}: a negative alignment pads on the right and a positive one on the left.
    /// </summary>
    /// <param name="stringBuilder">The string builder.</param>
    /// <param name="value">The value.</param>
    /// <param name="alignment">The alignment.</param>
    public static void AppendAligned(StringBuilder stringBuilder, string? value, int alignment)
    {
        if (alignment > 0)
        {
            var padding = alignment - (value?.Length ?? 0);
            if (padding > 0)
            {
                stringBuilder.Append(Constants.SpaceCharacter, padding);
            }

            stringBuilder.Append(value);
            return;
        }

        var startIndex = stringBuilder.Length;
        stringBuilder.Append(value);
        AppendPadding(stringBuilder, startIndex, -alignment);
    }

    /// <summary>
    /// Pads the text appended since <paramref name="startIndex"/> with spaces on the right, so it is at least <paramref name="width"/> characters wide.
    /// </summary>
    /// <param name="stringBuilder">The string builder.</param>
    /// <param name="startIndex">The index where the text starts.</param>
    /// <param name="width">The width.</param>
    public static void AppendPadding(StringBuilder stringBuilder, int startIndex, int width)
    {
        var padding = width - (stringBuilder.Length - startIndex);
        if (padding > 0)
        {
            stringBuilder.Append(Constants.SpaceCharacter, padding);
        }
    }

    public static int GetIndentation(int indent)
    {
        return indent * 2;
    }

    public static string GetUsage(string? name, string alias)
    {
        var hasName = !string.IsNullOrEmpty(name);
        if (string.IsNullOrEmpty(alias))
        {
            return hasName ? Constants.DashText + name + UsageNameEndText : string.Empty;
        }

        return hasName ? string.Concat(Constants.DashText, name, UsageAliasStartText, alias) : Constants.DoubleDashText + alias;
    }

    public static void AppendDefaultOrRequiredText(StringBuilder stringBuilder, IValue value, Settings settings)
    {
        if (value.IsRequired)
        {
            stringBuilder.Append(Constants.RequiredText);
            return;
        }

        stringBuilder.Append(Constants.DefaultText);
        var defaultValueHelpText = value.DefaultValueHelpText;
        if (defaultValueHelpText != null)
        {
            stringBuilder.Append(defaultValueHelpText);
            return;
        }

        var startIndex = stringBuilder.Length;
        value.SerializeDefaultTo(stringBuilder, settings);
        if (IsWhiteSpace(stringBuilder, startIndex))
        {
            stringBuilder.Length = startIndex;
            stringBuilder.Append(Constants.NoneText);
        }
    }

    public static string[] GetHelpLines(string? helpText)
    {
        var text = helpText ?? string.Empty;
        if (text.IndexOf('\n') < 0)
        {
            // Without a line feed there is nothing to replace or split, and an empty text gives a single empty line either way.
            return new[] { text };
        }

        var helpLines = text.Replace(Strings.WindowsNewLine, Strings.UnixNewLine).Split(new[] { Strings.UnixNewLine }, StringSplitOptions.RemoveEmptyEntries);
        return helpLines.Length == 0 ? new[] { string.Empty } : helpLines;
    }

    private static bool IsWhiteSpace(StringBuilder stringBuilder, int startIndex)
    {
        for (var i = startIndex; i < stringBuilder.Length; i++)
        {
            if (!char.IsWhiteSpace(stringBuilder[i]))
            {
                return false;
            }
        }

        return true;
    }
}