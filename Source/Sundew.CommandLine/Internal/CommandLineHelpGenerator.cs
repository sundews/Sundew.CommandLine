// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CommandLineHelpGenerator.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal;

using System;
using System.Collections.Generic;
using System.Text;
using Sundew.CommandLine.Internal.Helpers;
using Sundew.CommandLine.Internal.Verbs;

internal static class CommandLineHelpGenerator
{
    public static string CreateHelpText<TSuccess, TError>(
        VerbRegistry<TSuccess, TError> verbRegistries,
        ArgumentsAction<TSuccess, TError>? argumentsAction,
        Settings settings)
    {
        var stringBuilder = new StringBuilder();
        stringBuilder.AppendLine(Constants.HelpText);
        var textSizes = default(TextSizes);
        Measure(verbRegistries, argumentsAction, settings, ref textSizes, 0);
        AppendHelpText(stringBuilder, verbRegistries, argumentsAction, textSizes, 0, settings);
        return stringBuilder.ToString();
    }

    internal static void AppendHelpText<TSuccess, TError>(
        StringBuilder stringBuilder,
        VerbRegistry<TSuccess, TError>? verbRegistry,
        ArgumentsAction<TSuccess, TError>? argumentsAction,
        TextSizes textSizes,
        int indent,
        Settings settings)
    {
        if (verbRegistry != null)
        {
            if (verbRegistry.Verb != NullVerb.Instance)
            {
                AppendVerbHelpText(stringBuilder, verbRegistry.Verb, verbRegistry.HelpLines, textSizes, indent);
                AppendCommandLineHelpText(verbRegistry.Builder, stringBuilder, textSizes, indent, true, settings, false);
            }

            if (verbRegistry.HasVerbs)
            {
                if (indent == 0)
                {
                    stringBuilder.AppendLine(Constants.VerbsText);
                }

                foreach (var registry in verbRegistry.HelpVerbs)
                {
                    AppendHelpText(stringBuilder, registry, null, textSizes, indent + 1, settings);
                }
            }
        }

        if (argumentsAction != null)
        {
            var argumentsBuilder = argumentsAction.Builder;
            if (HasNamedArguments(argumentsBuilder) || argumentsBuilder.Values.HasValues)
            {
                if (indent == 0)
                {
                    AppendArgumentsHelpText(stringBuilder, argumentsAction.HelpLines, textSizes);
                }

                AppendCommandLineHelpText(argumentsBuilder, stringBuilder, textSizes, indent, false, settings, false);
            }
        }
    }

    internal static void AppendCommandLineHelpText(
        ArgumentsBuilder argumentsBuilder,
        StringBuilder stringBuilder,
        TextSizes textSizes,
        int indent,
        bool isVerbArgument,
        Settings settings,
        bool isForNested)
    {
        if (HasNamedArguments(argumentsBuilder))
        {
            // The help options are added in the order of their index, so they are already sorted by it.
            var helpOptions = argumentsBuilder.HelpOptions;
            for (var i = 0; i < helpOptions.Count; i++)
            {
                helpOptions[i].AppendHelpText(stringBuilder, settings, indent, textSizes, isVerbArgument, isForNested);
            }
        }

        argumentsBuilder.Values.AppendHelpText(stringBuilder, textSizes, indent, isVerbArgument, settings);
    }

    private static void AppendVerbHelpText(StringBuilder stringBuilder, IVerb verb, string[] helpLines, TextSizes textSizes, int indent)
    {
        var verbNameMaxLength = Math.Max(textSizes.VerbNameMaxLength, textSizes.ValuesMaxLength);
        stringBuilder.Append(Constants.SpaceCharacter);
        var startIndex = stringBuilder.Length;
        stringBuilder.Append(Constants.SpaceCharacter, HelpTextHelper.GetIndentation(indent));
        stringBuilder.Append(verb.Name);
        var shortName = verb.ShortName;
        if (!string.IsNullOrEmpty(shortName))
        {
            stringBuilder.Append(Constants.SlashCharacter);
            stringBuilder.Append(shortName);
        }

        HelpTextHelper.AppendPadding(stringBuilder, startIndex, verbNameMaxLength);
        stringBuilder.Append(Constants.SpaceCharacter);
        stringBuilder.AppendLine(helpLines[0]);
        for (int i = 1; i < helpLines.Length; i++)
        {
            stringBuilder.Append(Constants.SpaceCharacter);
            HelpTextHelper.AppendAligned(stringBuilder, Constants.SpaceText, -verbNameMaxLength);
            stringBuilder.Append(Constants.SpaceCharacter);
            stringBuilder.AppendLine(helpLines[i]);
        }
    }

    private static void AppendArgumentsHelpText(StringBuilder stringBuilder, string[] helpLines, TextSizes textSizes)
    {
        var argumentsMaxLength = textSizes.ValuesMaxLength + 1;
        HelpTextHelper.AppendAligned(stringBuilder, Constants.ArgumentsText, -argumentsMaxLength);
        stringBuilder.Append(Constants.SpaceCharacter);
        stringBuilder.AppendLine(helpLines[0]);
        for (int i = 1; i < helpLines.Length; i++)
        {
            stringBuilder.Append(Constants.SpaceCharacter);
            HelpTextHelper.AppendAligned(stringBuilder, Constants.SpaceText, -argumentsMaxLength);
            stringBuilder.Append(Constants.SpaceCharacter);
            stringBuilder.AppendLine(helpLines[i]);
        }
    }

    private static void Measure<TSuccess, TError>(VerbRegistry<TSuccess, TError>? verbRegistry, ArgumentsAction<TSuccess, TError>? argumentsAction, Settings settings, ref TextSizes textSizes, int indent)
    {
        if (verbRegistry != null)
        {
            if (verbRegistry.Verb != NullVerb.Instance)
            {
                var verb = verbRegistry.Verb;
                var shortName = verb.ShortName;
                var shortNameLength = string.IsNullOrEmpty(shortName) ? 0 : shortName!.Length + 1;
                textSizes.VerbNameMaxLength = Math.Max(textSizes.VerbNameMaxLength, verb.Name.Length + shortNameLength + HelpTextHelper.GetIndentation(indent));
                verbRegistry.Builder.CultureInfo = settings.CultureInfo;
                verbRegistry.Builder.Separators = settings.Separators;
                verbRegistry.Builder.PrepareBuilder(verb, false);
                MeasureArguments(verbRegistry.Builder, ref textSizes, true, indent);
            }

            if (verbRegistry.HasVerbs)
            {
                foreach (var registry in verbRegistry.HelpVerbs)
                {
                    Measure(registry, argumentsAction, settings, ref textSizes, indent + 1);
                }
            }
        }

        if (argumentsAction != null)
        {
            argumentsAction.Builder.CultureInfo = settings.CultureInfo;
            argumentsAction.Builder.Separators = settings.Separators;
            argumentsAction.Builder.PrepareBuilder(argumentsAction.Arguments, false);
            MeasureArguments(argumentsAction.Builder, ref textSizes, false, indent);
        }
    }

    private static void MeasureArguments(ArgumentsBuilder argumentsBuilder, ref TextSizes textSizes, bool isForVerb, int indent)
    {
        var additionalIndent = isForVerb ? 1 : 0;
        var indentation = HelpTextHelper.GetIndentation(indent) + 1 + additionalIndent;

        var hasValues = false;
        var valueNameMaxLength = 0;
        var helpTextMaxLength = 0;
        foreach (var value in argumentsBuilder.Values)
        {
            hasValues = true;
            valueNameMaxLength = Math.Max(valueNameMaxLength, value.Name.Length);
            helpTextMaxLength = Math.Max(helpTextMaxLength, GetMaxLength(value.HelpLines));
        }

        var tempValuesMaxLength = Math.Max(
            hasValues
                ? valueNameMaxLength + Constants.LessThanText.Length + Constants.GreaterThanText.Length + indentation
                : 0,
            textSizes.ValuesMaxLength);

        var hasNamedArguments = false;
        var nameMaxLength = 0;
        var aliasMaxLength = 0;
        var helpOptions = argumentsBuilder.HelpOptions;
        for (var i = 0; i < helpOptions.Count; i++)
        {
            if (helpOptions[i] is INamedArgumentInfo namedArgumentInfo)
            {
                hasNamedArguments = true;
                var separators = namedArgumentInfo.Separators;
                var isNesting = namedArgumentInfo.IsNesting ? 1 : 0;
                nameMaxLength = Math.Max(nameMaxLength, (namedArgumentInfo.Name?.Length ?? 0) + (separators.NameSeparator != Constants.SpaceCharacter ? 1 : 0) + isNesting + (namedArgumentInfo.IsChoice ? 1 : 0));
                aliasMaxLength = Math.Max(aliasMaxLength, namedArgumentInfo.Alias.Length + (separators.AliasSeparator != Constants.SpaceCharacter ? 1 : 0) + isNesting);
                helpTextMaxLength = Math.Max(helpTextMaxLength, GetMaxLength(namedArgumentInfo.HelpLines));
            }
        }

        textSizes.NameMaxLength = Math.Max(hasNamedArguments ? nameMaxLength + Constants.DashText.Length + indentation : 0, textSizes.NameMaxLength);
        textSizes.AliasMaxLength = Math.Max(Math.Max(hasNamedArguments ? aliasMaxLength + Constants.DoubleDashText.Length : 0, textSizes.AliasMaxLength), tempValuesMaxLength - textSizes.NameMaxLength - Constants.HelpSeparator.Length);
        textSizes.ValuesMaxLength = textSizes.NameMaxLength + Constants.HelpSeparator.Length + textSizes.AliasMaxLength;
        textSizes.HelpTextMaxLength = Math.Max(helpTextMaxLength, textSizes.HelpTextMaxLength);
    }

    // Every option and switch is also a help option, so this tells whether the builder has any options or switches.
    private static bool HasNamedArguments(ArgumentsBuilder argumentsBuilder)
    {
        var helpOptions = argumentsBuilder.HelpOptions;
        for (var i = 0; i < helpOptions.Count; i++)
        {
            if (helpOptions[i] is INamedArgumentInfo)
            {
                return true;
            }
        }

        return false;
    }

    private static int GetMaxLength(IReadOnlyList<string> lines)
    {
        var maxLength = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            maxLength = Math.Max(maxLength, lines[i].Length);
        }

        return maxLength;
    }
}