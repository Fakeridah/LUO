# LUO Project MCP

This is a local, read-only MCP server for finding LUO code and Unity asset references. It uses only the Python standard library and scans the current repository when a tool is called, so newly added scripts are discoverable without regenerating a database.

## Set up on another computer

1. Clone the LUO repository and open a PowerShell terminal at the project root.
2. Install Python 3.9 or later. To also use live scene and Console tools, install Unity CLI and open this project in Unity once.
3. Run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File Tools/LUOProjectMCP/setup.ps1
   ```

4. Restart Codex, open LUO, and type `/mcp` to confirm `luo_project` is listed. The setup script creates a machine-local `.codex/config.toml`; it is ignored by Git because its paths depend on the computer.

For GitHub, include `.gitignore` and the contents of `Tools/` (`AI_HANDOFF_GOKZ_UNITY_LUO.md` and `LUOProjectMCP/`). The root `ThirdParty/` reference snapshots remain excluded. Do not upload `.codex/config.toml`, `__pycache__`, or `.pyc` files.

## Tools

- `project_overview`: Unity version, code counts, and Ridah feature folders.
- `find_feature`: bilingual feature search using `feature_aliases.json`.
- `search_code`: ranked source search in `Assets`, `ExternalPackages`, `Packages`, and `ProjectSettings`.
- `find_console_commands`: registered command name, help, aliases, and implementation file.
- `trace_symbol`: declarations and references to a type or method.
- `find_asset_references`: scenes, prefabs, and assets referencing a script/asset GUID.
- `read_source`: bounded source read.
- `get_working_tree`: read-only Git status; no stage, commit, or push operation is exposed.
- `console_command_template`: returns a command scaffold without creating a file.

Unity Editor state remains available through the Unity CLI MCP server configured for this project. Use that server for live scene hierarchy, component values, and Unity Console messages; use `luo_project` for repository source and asset-reference searches.

Codex reads the project-local `.codex/config.toml` when it starts. Restart Codex after creating or changing that configuration before expecting the `luo_project` tools to appear.

The index tools do not edit files. They report static references; Unity reflection, runtime-generated calls, and event subscriptions may need tracing through their registration sites or live Editor state.
