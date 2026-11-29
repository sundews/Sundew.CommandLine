// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VerbRegistry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.CommandLine.Internal.Verbs;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sundew.Base;
using Sundew.CommandLine.Internal.Helpers;

internal class VerbRegistry<TSuccess, TError> : IVerbBuilder<TSuccess, TError>, IVerbRegistry<TSuccess, TError>
{
    private Dictionary<ReadOnlyMemory<char>, VerbRegistry<TSuccess, TError>>? verbRegistries;
    private List<VerbRegistry<TSuccess, TError>>? helpVerbses;
    private ArgumentsBuilder? builder;

    public VerbRegistry(IVerb verb, Func<IVerb, ValueTask<R<TSuccess, ParserError<TError>>>> handler, Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
    {
        this.Verb = verb;
        this.Handler = handler;
        this.HelpLines = HelpTextHelper.GetHelpLines(verb.HelpText);
        verbBuilderAction?.Invoke(this);
    }

    public ArgumentsBuilder Builder => this.builder ??= new ArgumentsBuilder();

    public bool HasVerbs => this.verbRegistries?.Count > 0;

    public IEnumerable<VerbRegistry<TSuccess, TError>> VerbRegistries => this.verbRegistries?.Values ?? (IEnumerable<VerbRegistry<TSuccess, TError>>)Array.Empty<VerbRegistry<TSuccess, TError>>();

    public IEnumerable<VerbRegistry<TSuccess, TError>> HelpVerbs => this.helpVerbses ?? (IEnumerable<VerbRegistry<TSuccess, TError>>)Array.Empty<VerbRegistry<TSuccess, TError>>();

    public IVerb Verb { get; }

    public Func<IVerb, ValueTask<R<TSuccess, ParserError<TError>>>> Handler { get; }

    public string[] HelpLines { get; }

    public TVerb AddVerb<TVerb>(
        TVerb verb,
        Func<TVerb, R<TSuccess, ParserError<TError>>> verbHandler)
        where TVerb : IVerb
    {
        this.AddVerb(verb, verbHandler, null);
        return verb;
    }

    public TVerb AddVerb<TVerb>(
        TVerb verb,
        Func<TVerb, ValueTask<R<TSuccess, ParserError<TError>>>> verbHandler)
        where TVerb : IVerb
    {
        this.AddVerb(verb, verbHandler, null);
        return verb;
    }

    public TVerb AddVerb<TVerb>(
        TVerb verb,
        Func<TVerb, R<TSuccess, ParserError<TError>>> verbHandler,
        Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
        where TVerb : IVerb
    {
        this.AddVerbRegistry(verb, parsedVerb => new ValueTask<R<TSuccess, ParserError<TError>>>(verbHandler((TVerb)parsedVerb)), verbBuilderAction);
        return verb;
    }

    public TVerb AddVerb<TVerb>(
        TVerb verb,
        Func<TVerb, ValueTask<R<TSuccess, ParserError<TError>>>> verbHandler,
        Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
        where TVerb : IVerb
    {
        this.AddVerbRegistry(verb, parsedVerb => verbHandler((TVerb)parsedVerb), verbBuilderAction);
        return verb;
    }

    public bool TryGetValue(ReadOnlyMemory<char> verb, out VerbRegistry<TSuccess, TError> verbRegistry)
    {
        if (this.verbRegistries == null)
        {
            verbRegistry = default!;
            return false;
        }

        return this.verbRegistries.TryGetValue(verb, out verbRegistry);
    }

    private void AddVerbRegistry(IVerb verb, Func<IVerb, ValueTask<R<TSuccess, ParserError<TError>>>> handler, Action<IVerbBuilder<TSuccess, TError>>? verbBuilderAction)
    {
        var verbRegistry = new VerbRegistry<TSuccess, TError>(verb, handler, verbBuilderAction);
        var verbRegistries = this.verbRegistries ??= new Dictionary<ReadOnlyMemory<char>, VerbRegistry<TSuccess, TError>>(ReadOnlyMemoryCharEqualityComparer.Instance);
        verbRegistries.Add(verb.Name.AsMemory(), verbRegistry);
        (this.helpVerbses ??= new List<VerbRegistry<TSuccess, TError>>()).Add(verbRegistry);
        if (!string.IsNullOrEmpty(verb.ShortName))
        {
            verbRegistries.Add(verb.ShortName!.AsMemory(), verbRegistry);
        }
    }
}