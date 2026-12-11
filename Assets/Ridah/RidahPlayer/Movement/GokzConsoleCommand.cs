using System.Collections.Generic;
using ConsoleUtility;
using UnityEngine;

namespace RidahFPS.Controllers
{
    /// <summary>
    /// Bridges the project's GOKZ command handler to the runtime developer console.
    /// Commands can be entered as "gokz start" or through their direct aliases.
    /// </summary>
    [AutoRegisterConsoleCommand]
    public sealed class GokzConsoleCommand : IConsoleCommand
    {
        private static readonly string[] DirectAliases =
        {
            "start", "stop", "pause", "resume",
            "cp", "checkpoint", "tp", "teleport", "prev", "next", "undo",
            "saveloc", "loadloc", "measure1", "measure2", "measure",
            "mode", "replay", "paint", "sm_paint", "sm_paintoptions"
        };

        private const string HelpText =
            "GOKZ commands: start, stop, pause, resume, cp/checkpoint, tp/teleport, " +
            "prev, next, undo, saveloc, loadloc, measure1, measure2, measure, " +
            "mode <vanilla|simplekz|kztimer>, replay <start|stop|save>, " +
            "paint [options|color <name>|size <small|medium|big>|clear]. " +
            "Prefix a command with 'gokz' or use its direct name.";

        public string name => "gokz";
        public string summary => "Runs local GOKZ timer, checkpoint, movement and replay commands.";
        public string help => HelpText;

        public IEnumerable<Console.Alias> aliases
        {
            get
            {
                foreach (string alias in DirectAliases)
                    yield return Console.Alias.Get(alias, "gokz " + alias);
            }
        }

        public void Execute(string[] args)
        {
            if (args == null || args.Length == 0 ||
                args[0].Equals("help", System.StringComparison.OrdinalIgnoreCase))
            {
                Console.Log("GOKZ", HelpText);
                return;
            }

            GokzPlayerFeatures features = GokzPlayerFeatures.Instance;
            if (features == null)
            {
                Console.Log("GOKZ", "GOKZ player features are not active in this scene.", LogType.Warning);
                return;
            }

            bool succeeded = features.ExecuteCommand(string.Join(" ", args));
            string result = features.LastCommandResult;
            if (!string.IsNullOrEmpty(result))
                Console.Log("GOKZ", result, succeeded ? LogType.Log : LogType.Warning);
        }
    }
}