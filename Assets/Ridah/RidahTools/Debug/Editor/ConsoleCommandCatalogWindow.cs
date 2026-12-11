using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ConsoleUtility;
using RidahFPS.ConsoleTools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class ConsoleCommandCatalogWindow : EditorWindow
{
    private const string CatalogPath = "Assets/Resources/LUOConsoleCommandCatalog.asset";
    private ConsoleCommandCatalog m_Catalog;
    private List<CommandDescription> m_Descriptions;
    private ScrollView m_CommandList;
    private Label m_Status;
    private string m_Search = string.Empty;

    [MenuItem("Tools/LUO/Console Command Catalog")]
    public static void Open()
    {
        ConsoleCommandCatalogWindow window = GetWindow<ConsoleCommandCatalogWindow>();
        window.titleContent = new GUIContent("Console Commands");
        window.minSize = new Vector2(740f, 560f);
        window.LoadCatalog();
        window.BuildInterface();
    }

    public void CreateGUI()
    {
        LoadCatalog();
        BuildInterface();
    }

    private void LoadCatalog()
    {
        m_Catalog = AssetDatabase.LoadAssetAtPath<ConsoleCommandCatalog>(CatalogPath);
        if (m_Catalog == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            m_Catalog = CreateInstance<ConsoleCommandCatalog>();
            AssetDatabase.CreateAsset(m_Catalog, CatalogPath);
            AssetDatabase.SaveAssets();
        }

        if (m_Catalog.commands == null)
            m_Catalog.commands = new List<ConsoleCommandNameEntry>();

        SynchronizeCatalogWithCode();
    }

    private void SynchronizeCatalogWithCode()
    {
        m_Descriptions = DiscoverCommands();
        var liveTypes = new HashSet<string>(m_Descriptions.Select(description => description.ImplementationType));
        bool changed = m_Catalog.commands.RemoveAll(entry => entry == null || !liveTypes.Contains(entry.implementationType)) > 0;

        foreach (CommandDescription description in m_Descriptions)
        {
            ConsoleCommandNameEntry entry = m_Catalog.commands.FirstOrDefault(candidate =>
                string.Equals(candidate.implementationType, description.ImplementationType, StringComparison.Ordinal));

            if (entry == null)
            {
                m_Catalog.commands.Add(new ConsoleCommandNameEntry
                {
                    implementationType = description.ImplementationType,
                    sourceName = description.SourceName,
                    commandName = description.SourceName
                });
                changed = true;
                continue;
            }

            if (!string.Equals(entry.sourceName, description.SourceName, StringComparison.Ordinal))
            {
                if (string.Equals(entry.commandName, entry.sourceName, StringComparison.Ordinal))
                    entry.commandName = description.SourceName;

                entry.sourceName = description.SourceName;
                changed = true;
            }
        }

        if (changed)
        {
            EditorUtility.SetDirty(m_Catalog);
            AssetDatabase.SaveAssets();
        }
    }

    private void BuildInterface()
    {
        rootVisualElement.Clear();
        rootVisualElement.style.paddingLeft = 12;
        rootVisualElement.style.paddingRight = 12;
        rootVisualElement.style.paddingTop = 10;
        rootVisualElement.style.paddingBottom = 10;

        var title = new Label("LUO 控制台命令目录");
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        title.style.fontSize = 16;
        rootVisualElement.Add(title);
        rootVisualElement.Add(new Label("集中查看命令、功能说明、用法和别名。此目录只编辑命令名，实际功能由命令代码实现。新命令统一使用小写 kebab-case 名称、summary 写一句功能说明、help 写用法和参数；带 AutoRegisterConsoleCommand 的新命令会自动列入。"));

        var toolbar = new VisualElement();
        toolbar.style.flexDirection = FlexDirection.Row;
        toolbar.style.marginTop = 8;
        toolbar.style.marginBottom = 6;

        var search = new ToolbarSearchField { value = m_Search };
        search.style.flexGrow = 1;
        search.RegisterValueChangedCallback(evt =>
        {
            m_Search = evt.newValue ?? string.Empty;
            RefreshCommandList();
        });
        toolbar.Add(search);
        toolbar.Add(new Button(RefreshCatalog) { text = "刷新命令" });
        toolbar.Add(new Button(SaveCatalog) { text = "保存名称" });
        toolbar.Add(new Button(SelectCatalog) { text = "选择目录资产" });
        rootVisualElement.Add(toolbar);

        m_Status = new Label("新命令在代码中提供 summary/help；改名后重新进入 Play Mode 生效。");
        m_Status.style.marginBottom = 6;
        rootVisualElement.Add(m_Status);

        m_CommandList = new ScrollView(ScrollViewMode.Vertical);
        m_CommandList.style.flexGrow = 1;
        rootVisualElement.Add(m_CommandList);
        RefreshCommandList();
    }

    private void RefreshCommandList()
    {
        if (m_CommandList == null || m_Catalog == null || m_Descriptions == null)
            return;

        m_CommandList.Clear();
        foreach (CommandDescription description in m_Descriptions)
        {
            ConsoleCommandNameEntry entry = m_Catalog.commands.FirstOrDefault(candidate =>
                string.Equals(candidate.implementationType, description.ImplementationType, StringComparison.Ordinal));
            if (entry == null)
                continue;

            string searchable = string.Join(" ", entry.commandName, description.SourceName, description.Summary,
                description.Help, description.Aliases, description.ImplementationType);
            if (!string.IsNullOrWhiteSpace(m_Search) &&
                searchable.IndexOf(m_Search, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            string matchingHelp = GetMatchingHelpLines(description.Help, m_Search);

            var foldout = new Foldout
            {
                text = $"{entry.commandName}  ·  {description.Summary}",
                value = false
            };
            foldout.style.marginBottom = 3;

            var nameField = new TextField("命令名")
            {
                value = entry.commandName,
                isDelayed = true
            };
            nameField.RegisterValueChangedCallback(evt =>
            {
                entry.commandName = evt.newValue.Trim();
                foldout.text = $"{entry.commandName}  ·  {description.Summary}";
                EditorUtility.SetDirty(m_Catalog);
                UpdateValidationStatus();
            });
            foldout.Add(nameField);
            foldout.Add(new Label(string.IsNullOrWhiteSpace(description.Summary)
                ? "功能：缺少 summary，请在命令代码中补充。"
                : "功能：" + description.Summary));
            foldout.Add(new Label(string.IsNullOrWhiteSpace(description.Help)
                ? "用法和参数：缺少 help，请在命令代码中补充。"
                : "用法和参数：\n" + description.Help));
            if (!string.IsNullOrWhiteSpace(description.Aliases))
                foldout.Add(new Label("别名：" + description.Aliases));
            foldout.Add(new Label("实现类：" + description.ImplementationType));

            var commandEntry = new VisualElement();
            commandEntry.style.marginBottom = 5;
            commandEntry.Add(foldout);
            if (!string.IsNullOrWhiteSpace(description.Aliases))
            {
                var aliases = new Label("可直接输入：" + description.Aliases);
                aliases.style.marginLeft = 18;
                aliases.style.marginTop = -2;
                aliases.style.marginBottom = 4;
                aliases.style.fontSize = 11;
                commandEntry.Add(aliases);
            }
            if (!string.IsNullOrWhiteSpace(matchingHelp))
            {
                var matchedFeatures = new Label("匹配功能：\n" + matchingHelp);
                matchedFeatures.style.marginLeft = 18;
                matchedFeatures.style.marginBottom = 6;
                matchedFeatures.style.whiteSpace = WhiteSpace.Normal;
                commandEntry.Add(matchedFeatures);
            }
            m_CommandList.Add(commandEntry);
        }

        UpdateValidationStatus();
    }

    private void UpdateValidationStatus()
    {
        if (m_Status == null || m_Catalog == null)
            return;

        string error = FindValidationError();
        m_Status.text = error ?? "命令名规范：小写字母开头，只用小写字母、数字和短横线。更改后重新进入 Play Mode 生效。";
        m_Status.style.color = error == null ? new Color(0.67f, 0.82f, 0.67f) : new Color(1f, 0.55f, 0.45f);
    }

    private string FindValidationError()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var aliases = new HashSet<string>(m_Descriptions
            .SelectMany(description => (description.Aliases ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(alias => alias.Trim())), StringComparer.OrdinalIgnoreCase);

        foreach (CommandDescription description in m_Descriptions)
        {
            ConsoleCommandNameEntry entry = m_Catalog.commands.FirstOrDefault(candidate =>
                string.Equals(candidate.implementationType, description.ImplementationType, StringComparison.Ordinal));
            if (entry == null || !IsValidCommandName(entry.commandName))
                return $"命令名格式错误：{(entry == null ? description.SourceName : entry.commandName)}";
            if (!names.Add(entry.commandName))
                return $"命令名重复：{entry.commandName}";
            if (aliases.Contains(entry.commandName))
                return $"命令名与现有别名冲突：{entry.commandName}";
        }

        return null;
    }

    private static bool IsValidCommandName(string value)
    {
        if (string.IsNullOrEmpty(value) || value[0] < 'a' || value[0] > 'z')
            return false;

        return value.All(character =>
            (character >= 'a' && character <= 'z') ||
            (character >= '0' && character <= '9') ||
            character == '-');
    }

    private void RefreshCatalog()
    {
        SynchronizeCatalogWithCode();
        BuildInterface();
    }

    private static string GetMatchingHelpLines(string help, string search)
    {
        if (string.IsNullOrWhiteSpace(help) || string.IsNullOrWhiteSpace(search))
            return string.Empty;

        string[] lines = help.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join("\n", lines.Where(line =>
            line.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private void SaveCatalog()
    {
        string error = FindValidationError();
        if (error != null)
        {
            m_Status.text = error;
            return;
        }

        EditorUtility.SetDirty(m_Catalog);
        AssetDatabase.SaveAssets();
        m_Status.text = "命令名称已保存；重新进入 Play Mode 后应用。";
    }

    private void SelectCatalog()
    {
        Selection.activeObject = m_Catalog;
        EditorGUIUtility.PingObject(m_Catalog);
    }

    private static List<CommandDescription> DiscoverCommands()
    {
        var descriptions = new List<CommandDescription>();
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (Type type in GetLoadableTypes(assembly))
            {
                if (type == null || type.IsAbstract || !typeof(IConsoleCommand).IsAssignableFrom(type) ||
                    !Attribute.IsDefined(type, typeof(AutoRegisterConsoleCommandAttribute)))
                    continue;

                try
                {
                    if (!(Activator.CreateInstance(type) is IConsoleCommand command))
                        continue;

                    descriptions.Add(new CommandDescription
                    {
                        SourceName = command.name,
                        Summary = command.summary,
                        Help = command.help,
                        Aliases = command.aliases == null
                            ? string.Empty
                            : string.Join(", ", command.aliases.Select(alias => alias.AliasString)),
                        ImplementationType = type.FullName
                    });
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Console command catalog could not inspect {type.FullName}: {exception.Message}");
                }
            }
        }

        return descriptions.OrderBy(description => description.SourceName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type != null);
        }
        catch
        {
            return Array.Empty<Type>();
        }
    }

    private sealed class CommandDescription
    {
        public string SourceName;
        public string Summary;
        public string Help;
        public string Aliases;
        public string ImplementationType;
    }
}
