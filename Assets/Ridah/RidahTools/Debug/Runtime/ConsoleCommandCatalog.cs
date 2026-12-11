using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ConsoleUtility;
using UnityEngine;
using RuntimeConsole = ConsoleUtility.Console;

namespace RidahFPS.ConsoleTools
{
    [CreateAssetMenu(menuName = "Ridah/Console Command Catalog", fileName = "LUOConsoleCommandCatalog")]
    public sealed class ConsoleCommandCatalog : ScriptableObject
    {
        public List<ConsoleCommandNameEntry> commands = new List<ConsoleCommandNameEntry>();
    }

    [Serializable]
    public sealed class ConsoleCommandNameEntry
    {
        [Tooltip("Stable code identity. Managed by the command catalog window.")]
        public string implementationType;

        [Tooltip("Command name declared by the implementation.")]
        public string sourceName;

        [Tooltip("Runtime command name. Use lowercase letters, digits, and hyphens.")]
        public string commandName;
    }

    internal static class ConsoleCommandCatalogRuntime
    {
        private const string CatalogResourceName = "LUOConsoleCommandCatalog";
        private static ConsoleCommandCatalog s_Catalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            s_Catalog = null;
            RuntimeConsole.onCommandRegistering -= ApplyConfiguredName;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SubscribeToRegistration()
        {
            s_Catalog = Resources.Load<ConsoleCommandCatalog>(CatalogResourceName);
            RuntimeConsole.onCommandRegistering -= ApplyConfiguredName;
            RuntimeConsole.onCommandRegistering += ApplyConfiguredName;
        }

        private static IConsoleCommand ApplyConfiguredName(IConsoleCommand command)
        {
            if (command == null || s_Catalog == null || s_Catalog.commands == null)
                return command;

            string implementationType = command.GetType().FullName;
            ConsoleCommandNameEntry entry = s_Catalog.commands.FirstOrDefault(candidate =>
                candidate != null && string.Equals(candidate.implementationType, implementationType, StringComparison.Ordinal));

            if (entry == null || string.IsNullOrWhiteSpace(entry.commandName))
                return command;

            string configuredName = entry.commandName.Trim();
            if (string.Equals(configuredName, command.name, StringComparison.Ordinal))
                return command;

            if (!IsValidCommandName(configuredName) || ConflictsWithCatalogEntry(configuredName, entry))
            {
                Debug.LogWarning($"Console command catalog: '{configuredName}' is invalid or conflicts with another command; '{command.name}' remains active.");
                return command;
            }

            foreach (IConsoleCommand registered in RuntimeConsole.listAllCommands())
            {
                if (string.Equals(registered.name, configuredName, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogWarning($"Console command catalog: '{configuredName}' is already registered; '{command.name}' remains active.");
                    return command;
                }

                if (registered.aliases != null && registered.aliases.Any(alias =>
                        string.Equals(alias.AliasString, configuredName, StringComparison.OrdinalIgnoreCase)))
                {
                    Debug.LogWarning($"Console command catalog: '{configuredName}' is already used as an alias; '{command.name}' remains active.");
                    return command;
                }
            }

            return new RenamedConsoleCommand(command, configuredName);
        }

        private static bool ConflictsWithCatalogEntry(string commandName, ConsoleCommandNameEntry current)
        {
            return s_Catalog.commands.Any(entry =>
            {
                if (entry == null || object.ReferenceEquals(entry, current))
                    return false;

                string otherName = string.IsNullOrWhiteSpace(entry.commandName) ? entry.sourceName : entry.commandName;
                return string.Equals(otherName?.Trim(), commandName, StringComparison.OrdinalIgnoreCase);
            });
        }

        private static bool IsValidCommandName(string commandName)
        {
            if (string.IsNullOrEmpty(commandName) || commandName[0] < 'a' || commandName[0] > 'z')
                return false;

            return commandName.All(character =>
                (character >= 'a' && character <= 'z') ||
                (character >= '0' && character <= '9') ||
                character == '-');
        }

        private sealed class RenamedConsoleCommand : IConsoleCommand
        {
            private readonly IConsoleCommand m_Source;
            private readonly string m_Name;

            public RenamedConsoleCommand(IConsoleCommand source, string name)
            {
                m_Source = source;
                m_Name = name;
            }

            public string name => m_Name;
            public string summary => m_Source.summary;
            public string help
            {
                get
                {
                    string sourceHelp = m_Source.help ?? string.Empty;
                    string namePattern = @"(?<![A-Za-z0-9_-])" + Regex.Escape(m_Source.name) + @"(?![A-Za-z0-9_-])";
                    return Regex.Replace(sourceHelp, namePattern, m_Name, RegexOptions.IgnoreCase);
                }
            }

            public IEnumerable<RuntimeConsole.Alias> aliases
            {
                get
                {
                    if (m_Source.aliases == null)
                        yield break;

                    foreach (RuntimeConsole.Alias alias in m_Source.aliases)
                    {
                        string target = alias.Command;
                        if (string.Equals(target, m_Source.name, StringComparison.OrdinalIgnoreCase))
                            target = m_Name;
                        else if (target.StartsWith(m_Source.name + " ", StringComparison.OrdinalIgnoreCase))
                            target = m_Name + target.Substring(m_Source.name.Length);

                        yield return RuntimeConsole.Alias.Get(alias.AliasString, target);
                    }
                }
            }

            public void Execute(string[] args)
            {
                m_Source.Execute(args);
            }
        }
    }
}
