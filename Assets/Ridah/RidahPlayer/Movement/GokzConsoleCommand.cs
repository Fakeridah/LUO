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
            // The console package already owns the global "pause" alias for "time pause".
            // Keep GOKZ pause available as "gokz pause" to avoid duplicate alias registration.
            "start", "startpos", "returnstart", "restart", "menu", "stop", "resume",
            "cp", "checkpoint", "tp", "teleport", "prev", "next",
            "saveloc", "loadloc", "measure1", "measure2", "measure",
            "mode", "replay", "paint", "sm_paint", "sm_paintoptions",
            "speed", "sm_speed", "options", "sm_options", "jso", "sm_jso"
        };

        private const string HelpText =
            "GOKZ commands: start, startpos/returnstart, restart, menu [on|off|toggle], " +
            "stop, gokz pause, resume, cp/checkpoint, tp/teleport, " +
            "prev, next, saveloc, loadloc, measure1, measure2, measure, " +
            "mode <vanilla|simplekz|kztimer>, replay <start|stop|save>, " +
            "paint [options|color <name>|size <small|medium|big>|clear], " +
            "\nHUD display commands:\n" +
            "sm_speed [on|off|toggle]: toggle GOKZ speed and takeoff speed.\n" +
            "sm_options keys [on|off|toggle]: toggle movement key indicators.\n" +
            "sm_options deadstrafe [on|off|toggle]: toggle the deadstrafe speed color.\n" +
            "sm_options jumpstats [on|off|toggle]: toggle the GOKZ jumpstats display.\n" +
            "sm_options strafe [on|off|toggle]: toggle per-strafe detail rows.\n" +
            "sm_jso jumpstats [on|off|toggle]: toggle the GOKZ jumpstats display.\n" +
            "sm_jso strafe [on|off|toggle]: toggle per-strafe detail rows.\n" +
            "Prefix a command with 'gokz' or use its direct name where available.\n" +
            "Use 'gokz pause' for the GOKZ timer; 'pause' belongs to the console time command.";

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
