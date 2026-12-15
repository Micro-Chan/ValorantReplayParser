using System.CommandLine;
using System.CommandLine.Help;
using CliReader.JsonExport;

namespace CliReader;

internal static class CliCommandFactory
{
    public static RootCommand Create()
    {
        var root = new RootCommand(
            "Parse VALORANT replay files and either log decoded activity or export it as JSON.");
        root.Subcommands.Add(CreateLogCommand());
        root.Subcommands.Add(CreateExportCommand());
        root.Subcommands.Add(CreateTimelineCommand());
        root.Subcommands.Add(CreateCoachCommand());
        root.Subcommands.Add(CreateCoachApiCommand());
        root.Subcommands.Add(CreateViewerCommand());
        root.SetAction(parseResult => new HelpAction().Invoke(parseResult));
        return root;
    }

    private static Command CreateLogCommand()
    {
        var replayPath = CreateReplayPathArgument();
        var command = new Command("log", "Log decoded replay activity and a parse summary.");
        command.Arguments.Add(replayPath);
        command.SetAction(parseResult =>
        {
            using var application = new CliApplication();
            return application.LogReplay(new LogOptions(parseResult.GetRequiredValue(replayPath).FullName));
        });
        return command;
    }

    private static Command CreateExportCommand()
    {
        var replayPath = CreateReplayPathArgument();
        var outputDirectory = new Option<DirectoryInfo>("--output", "-o")
        {
            Description = "Directory in which to create the JSON export bundle.",
            Required = true,
        };
        var profile = new Option<string>("--profile", "-p")
        {
            Description = "Parse profile: 'default' or 'viewer'.",
            DefaultValueFactory = _ => "default",
        };
        profile.AcceptOnlyFromAmong("default", "viewer");

        var command = new Command("export", "Export replay events and movement as versioned NDJSON.");
        command.Arguments.Add(replayPath);
        command.Options.Add(outputDirectory);
        command.Options.Add(profile);
        command.SetAction(parseResult =>
        {
            var profileName = parseResult.GetRequiredValue(profile);
            var options = ExportOptions.Create(
                parseResult.GetRequiredValue(replayPath).FullName,
                parseResult.GetRequiredValue(outputDirectory).FullName,
                profileName);
            using var application = new CliApplication();
            return application.ExportReplay(options);
        });
        return command;
    }

    private static Command CreateCoachApiCommand()
    {
        var path = new Argument<FileInfo>("replay-path");
        var maps = new Option<DirectoryInfo>("--maps") { Description = "Local geometry root" };
        var cache = new Option<DirectoryInfo>("--cache") { Description = "Local directory for indexed replays" };
        var command = new Command("coach-api", "Serve one offline replay over standard input and output (JSON Lines)")
        {
            path, maps, cache,
        };
        command.SetAction(r => Timeline.CoachApi.Run(r.GetValue(path)!.FullName,
            r.GetValue(maps)?.FullName ?? DefaultMapsFolder(), r.GetValue(cache)?.FullName));
        return command;
    }

    private static Command CreateCoachCommand()
    {
        var path = new Argument<FileInfo>("replay-path");
        var round = new Option<int?>("--round") { Description = "Expand a round into chronological events" };
        var start = new Option<float?>("--from") { Description = "Window start in absolute replay seconds (requires --round)" };
        var end = new Option<float?>("--to") { Description = "Window end in absolute replay seconds (requires --round)" };
        var player = new Option<string>("--player") { Description = "Focus mechanics and contacts on an agent, e.g. Jett A" };
        var hz = new Option<int>("--hz") { DefaultValueFactory = _ => 16, Description = "Potential contact samples per second (1-128)" };
        var maps = new Option<DirectoryInfo>("--maps");
        var output = new Option<FileInfo>("--output", "-o");
        var investigate = new Option<bool>("--investigate") { Description = "Select and explain replay moments with supporting events" };
        var limit = new Option<int?>("--limit") { Description = "Maximum investigations (1-25, default 5)" };
        var command = new Command("coach", "JSONL match index, round or detailed movement window")
        {
            path, round, start, end, player, hz, maps, output, investigate, limit,
        };
        command.SetAction(r => Timeline.TimelineJsonWriter.Coach(r.GetValue(path)!.FullName,
            r.GetValue(output)?.FullName, r.GetValue(maps)?.FullName ?? DefaultMapsFolder(),
            r.GetValue(round), r.GetValue(start), r.GetValue(end), r.GetValue(player), r.GetValue(hz),
            r.GetValue(investigate), r.GetValue(limit)));
        return command;
    }

    private static Command CreateTimelineCommand()
    {
        var replayPath = CreateReplayPathArgument();
        var output = new Option<FileInfo?>("--output", "-o")
        {
            Description = "Write the timeline to this file instead of the console.",
        };
        var all = new Option<bool>("--all")
        {
            Description = "Also list every damage hit and internal effects (heal block, spike pickup, ...).",
        };

        var maps = new Option<DirectoryInfo?>("--maps")
        {
            Description = "Folder of locally extracted map geometry (one folder per map codename). Adds who could see whom at each kill. Default: the ValorantMaps folder in Documents when it exists.",
        };

        var json = new Option<bool>("--json")
        {
            Description = "Write the timeline as JSON lines (one event per line, players named once in the first line) for an AI coach or other programs.",
        };

        var command = new Command("timeline",
            "Print a round-by-round timeline (kills, assists, plants, utility, buffs/debuffs) for checking against the replay viewer.");
        command.Arguments.Add(replayPath);
        command.Options.Add(output);
        command.Options.Add(all);
        command.Options.Add(maps);
        command.Options.Add(json);
        command.SetAction(parseResult => new Timeline.TimelineRunner().Run(new Timeline.TimelineOptions(
            parseResult.GetRequiredValue(replayPath).FullName,
            parseResult.GetValue(output)?.FullName,
            parseResult.GetValue(all),
            parseResult.GetValue(maps)?.FullName ?? DefaultMapsFolder(),
            parseResult.GetValue(json))));
        return command;
    }

    private static Command CreateViewerCommand()
    {
        var replayPath = CreateReplayPathArgument();
        var output = new Option<FileInfo?>("--output", "-o")
        {
            Description = "The HTML file to write. Default: the replay's name with .html, in the current folder.",
        };
        var json = new Option<bool>("--json")
        {
            Description = "Write only the replay data as JSON (for a viewer page that loads replay.json).",
        };
        var minimaps = new Option<DirectoryInfo?>("--minimaps")
        {
            Description = "Folder caching minimaps downloaded from valorant-api.com. Default: ValorantReplayParser/minimaps in local app data.",
        };

        var maps = new Option<DirectoryInfo?>("--maps")
        {
            Description = "Folder of locally extracted map geometry (one folder per map codename). View cones then reach the first wall. Default: the ValorantMaps folder in Documents when it exists.",
        };

        var command = new Command("viewer",
            "Write a 2D replay page: players, view directions, smokes, kills and plants on the minimap, with round jumps and playback speed.");
        command.Arguments.Add(replayPath);
        command.Options.Add(output);
        command.Options.Add(json);
        command.Options.Add(minimaps);
        command.Options.Add(maps);
        command.SetAction(parseResult =>
        {
            var replay = parseResult.GetRequiredValue(replayPath);
            var asJson = parseResult.GetValue(json);
            var target = parseResult.GetValue(output)?.FullName ??
                         Path.GetFullPath(Path.GetFileNameWithoutExtension(replay.Name) + (asJson ? ".json" : ".html"));
            return new Viewer.ViewerRunner().Run(new Viewer.ViewerOptions(
                replay.FullName, target, parseResult.GetValue(minimaps)?.FullName ?? Viewer.Minimaps.DefaultCacheFolder(), asJson,
                parseResult.GetValue(maps)?.FullName ?? DefaultMapsFolder()));
        });
        return command;
    }

    private static string? DefaultMapsFolder()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ValorantMaps");
        return Directory.Exists(folder) ? folder : null;
    }

    private static Argument<FileInfo> CreateReplayPathArgument()
    {
        var argument = new Argument<FileInfo>("replay-path")
        {
            Description = "Path to the VALORANT replay file.",
        };
        argument.AcceptExistingOnly();
        return argument;
    }
}
