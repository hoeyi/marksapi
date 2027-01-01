using ApiClient.Cache;
using ApiClient.Cache.Entity;
using Ichyd.Marksapi.Cli.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Ichyd.Marksapi.Cli.Verbs;

[ExcludeFromCodeCoverage]
public class CacheHandler
{
    const string Get = "--get";
    const string Contains = "--contains";
    const string Flush = "--flush";    
    const string Guid = "--guid";
    public static Command CreateCommand()
    {
        var command = new Command("cache", "Query or flush the request cache")
        {
            new Option<Guid>(Contains)
            {
                Description = "The id or command to search",
                Arity = ArgumentArity.ZeroOrOne
            },
            new Option<Guid>(Get)
            {
                Description = "Get a specific id",
                Arity = ArgumentArity.ZeroOrOne
            },
            new Option<string>(Flush)
            {
                Description = "Flush the request cache",
                Arity = ArgumentArity.ZeroOrOne
            }
        };

        command.Validators.Add(result =>
        {
            var optionIsPresent = result.Children
                .OfType<OptionResult>()
                .Any(x => command.Options.Contains(x.Option));

            if(!optionIsPresent)
                result.AddError("At least one option must be provided.");
        });

        command.SetAction((pr, ct) =>
        {
            Guid? get = pr.GetValue<Guid?>(Get);
            Guid? contains = pr.GetValue<Guid?>(Contains);
            string? flush = pr.GetValue<string>(Flush);

            if(contains is not null)
                return Handle(Contains, contains ?? System.Guid.Empty);
            if(get is not null)
                return Handle(Get, get ?? System.Guid.Empty);
            if(!string.IsNullOrEmpty(flush))
                return Handle(Flush, System.Guid.Empty);

            throw new ArgumentException($"Missing one of required options.");
        });

        return command;
    }

    private static async Task Handle(string option, Guid guid)
    {
        var result = option switch
        {
            Contains => HandleContains(Program.Services, guid),
            Get => HandleGet(Program.Services, guid),
            Flush => HandleFlush(Program.Services),
            _ => null
        };

        if(result is null)
            Console.WriteLine(
                $"Missing one of required options: {Contains}, {Get}, {Flush}");
        else
            await result;
    }

    private static async Task HandleContains(
        IServiceProvider serviceProvider,
        Guid guid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentOutOfRangeException.ThrowIfEqual(guid, System.Guid.Empty, nameof(guid));

        var logger = serviceProvider.GetRequiredService<ILogger>();
        var requestCache = serviceProvider.GetRequiredService<IRequestCache>();

        // ceate an empty request. we only match by id
        // TODO: revise or separate an id-only method.
        var result = requestCache
                        .ContainsAsync(
                            request: new(id: guid, command: string.Empty),
                            cancellationToken);
        await result;

        if (result.IsCanceled)
            Console.WriteLine("Request query cancelled.");

        if(result.IsCompletedSuccessfully)
            if(result.Result)
                Console.WriteLine($"Found request with id: {guid}.");
            else
                Console.WriteLine($"No request found with id: {guid}.");
        else
            Console.WriteLine("Failed to query request cache. Check the logs.");
    }   

    private static async Task HandleGet(
        IServiceProvider serviceProvider,
        Guid guid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentOutOfRangeException.ThrowIfEqual(guid, System.Guid.Empty, nameof(guid));

        var logger = serviceProvider.GetRequiredService<ILogger>();
        var requestCache = serviceProvider.GetRequiredService<IRequestCache>();

        var result = requestCache.GetAsync(id: guid,cancellationToken);

        await result;

        if (result.IsCanceled)
            Console.WriteLine("Request query cancelled.");

        if(result.IsCompletedSuccessfully)
            if(result.Result is not null)
            {
                var jsonStr = JsonSerializer.Serialize(result.Result);
                Console.Write($"{jsonStr}\n");
            }
            else
                Console.WriteLine($"No request found with id: {guid}.");
        else
            Console.WriteLine("Failed to query request cache. Check the logs.");
    } 

    private static async Task HandleFlush(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var logger = serviceProvider.GetRequiredService<ILogger>();
        var requestCache = serviceProvider.GetRequiredService<IRequestCache>();

        var result = requestCache.FlushAsync(cancellationToken);
        await result;

        if (result.IsCanceled)
            Console.WriteLine("Request query cancelled.");

        if(result.IsCompletedSuccessfully)
            Console.WriteLine("Successfully flushed request cache.");
        if(result.IsFaulted && logger.IsEnabled(LogLevel.Error))
            Console.WriteLine("Failed to flush request cache. Check the logs.");
    }
}
