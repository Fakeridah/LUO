#!/usr/bin/env python3
"""Read-only, project-specific MCP tools for navigating the LUO Unity project."""

from __future__ import annotations

import json
import os
import re
import subprocess
import sys
from pathlib import Path
from typing import Any


PROJECT_ROOT = Path(__file__).resolve().parents[2]
ALIAS_FILE = Path(__file__).with_name("feature_aliases.json")
CODE_EXTENSIONS = {
    ".cs", ".shader", ".compute", ".hlsl", ".cginc", ".glsl",
    ".asmdef", ".asmref", ".json", ".md", ".txt", ".uxml", ".uss",
}
ASSET_REFERENCE_EXTENSIONS = {
    ".prefab", ".unity", ".asset", ".mat", ".controller", ".anim",
    ".overridecontroller",
}
SKIP_DIRS = {
    ".git", ".svn", ".vs", ".idea", "Library", "Temp", "Logs",
    "obj", "bin", "Build", "Builds", "UserSettings", "Recordings",
}
SCOPE_ROOTS = {
    "ridah": [PROJECT_ROOT / "Assets" / "Ridah"],
    "assets": [PROJECT_ROOT / "Assets"],
    "external": [PROJECT_ROOT / "ExternalPackages"],
    "packages": [PROJECT_ROOT / "Packages"],
    "settings": [PROJECT_ROOT / "ProjectSettings"],
    "console": [
        PROJECT_ROOT / "Assets" / "Ridah" / "RidahPlayer" / "Movement",
        PROJECT_ROOT / "Assets" / "Ridah" / "RidahTools" / "Debug",
        PROJECT_ROOT / "ExternalPackages" / "net.peeweek.console",
    ],
    "project": [
        PROJECT_ROOT / "Assets",
        PROJECT_ROOT / "ExternalPackages",
        PROJECT_ROOT / "Packages",
        PROJECT_ROOT / "ProjectSettings",
    ],
}


def load_aliases() -> dict[str, list[str]]:
    try:
        value = json.loads(ALIAS_FILE.read_text(encoding="utf-8"))
        return {
            str(key).casefold(): [str(item) for item in items]
            for key, items in value.items()
            if isinstance(items, list)
        }
    except (OSError, json.JSONDecodeError):
        return {}


FEATURE_ALIASES = load_aliases()
TEXT_CACHE: dict[str, tuple[int, int, str]] = {}


def relative(path: Path) -> str:
    return path.resolve().relative_to(PROJECT_ROOT).as_posix()


def iter_files(scope: str, extensions: set[str] | None = None):
    roots = SCOPE_ROOTS.get(scope)
    if roots is None:
        raise ValueError(f"Unknown scope '{scope}'. Choose: {', '.join(SCOPE_ROOTS)}")
    for root in roots:
        if not root.exists():
            continue
        for current, dirs, filenames in os.walk(root):
            dirs[:] = sorted(name for name in dirs if name not in SKIP_DIRS)
            for filename in filenames:
                path = Path(current, filename)
                suffix = path.suffix.casefold()
                if extensions is None or suffix in extensions:
                    yield path


def read_text(path: Path) -> str | None:
    try:
        stat = path.stat()
        if stat.st_size > 2_000_000:
            return None
        key = str(path)
        cached = TEXT_CACHE.get(key)
        if cached and cached[0] == stat.st_mtime_ns and cached[1] == stat.st_size:
            return cached[2]
        content = path.read_text(encoding="utf-8-sig", errors="replace")
        TEXT_CACHE[key] = (stat.st_mtime_ns, stat.st_size, content)
        return content
    except OSError:
        return None


def query_terms(query: str) -> tuple[list[str], list[str]]:
    normalized = query.casefold().strip()
    expansions: list[str] = []
    matched_aliases: list[str] = []
    for alias, values in FEATURE_ALIASES.items():
        found = (
            bool(re.search(rf"(?<![a-z0-9_]){re.escape(alias)}(?![a-z0-9_])", normalized))
            if alias.isascii()
            else alias in normalized
        )
        if found:
            matched_aliases.append(alias)
            expansions.extend(values)
    tokens = re.findall(r"[a-zA-Z_][a-zA-Z0-9_.-]*|[\u3400-\u9fff]+", query)
    terms = list(dict.fromkeys(
        [query.strip()] + tokens + expansions
    ))
    return [term for term in terms if term], matched_aliases


def search_matches(query: str, scope: str, limit: int) -> dict[str, Any]:
    terms, matched_aliases = query_terms(query)
    folded_terms = [term.casefold() for term in terms]
    exact = query.casefold().strip()
    results: list[dict[str, Any]] = []

    for path in iter_files(scope, CODE_EXTENSIONS):
        rel = relative(path)
        path_folded = rel.casefold()
        path_hits = [term for term in folded_terms if term and term in path_folded]
        score = 8 * len(path_hits)
        snippets: list[dict[str, Any]] = []
        content = read_text(path)
        if content is None:
            continue
        for line_number, line in enumerate(content.splitlines(), 1):
            line_folded = line.casefold()
            hits = [term for term in folded_terms if term and term in line_folded]
            if not hits:
                continue
            score += min(5, len(set(hits))) * 2
            if exact and exact in line_folded:
                score += 5
            if len(snippets) < 3:
                snippets.append({
                    "line": line_number,
                    "text": line.strip()[:320],
                })
        if score:
            results.append({"path": rel, "score": score, "matches": snippets})

    results.sort(key=lambda item: (-item["score"], item["path"].casefold()))
    return {
        "query": query,
        "scope": scope,
        "expanded_terms": terms,
        "matched_aliases": matched_aliases,
        "results": results[:limit],
        "total_matches": len(results),
    }


def class_body(source: str, opening_index: int) -> str:
    brace = source.find("{", opening_index)
    if brace < 0:
        return ""
    depth = 0
    index = brace
    in_string = False
    verbatim = False
    escaped = False
    while index < len(source):
        char = source[index]
        if in_string:
            if verbatim and char == '"' and index + 1 < len(source) and source[index + 1] == '"':
                index += 2
                continue
            if escaped:
                escaped = False
            elif char == "\\" and not verbatim:
                escaped = True
            elif char == '"':
                in_string = False
            index += 1
            continue
        if char == '"':
            in_string = True
            verbatim = index > 0 and source[index - 1] == "@"
        elif char == "{":
            depth += 1
        elif char == "}":
            depth -= 1
            if depth == 0:
                return source[brace + 1:index]
        index += 1
    return source[brace + 1:]


def string_property(body: str, property_name: str) -> str:
    literal_pattern = r'@?"((?:""|\\.|[^"\\])*)"'
    match = re.search(
        rf"\b{re.escape(property_name)}\s*=>\s*{literal_pattern}",
        body,
        re.DOTALL,
    )
    if match:
        return match.group(1).replace('""', '"').strip()

    reference = re.search(rf"\b{re.escape(property_name)}\s*=>\s*([A-Za-z_]\w*)\s*;", body)
    if not reference:
        return ""
    constant = re.search(
        rf"\bconst\s+string\s+{re.escape(reference.group(1))}\s*=\s*(.*?);",
        body,
        re.DOTALL,
    )
    if not constant:
        return ""
    values = [value.replace('""', '"') for value in re.findall(literal_pattern, constant.group(1), re.DOTALL)]
    return "".join(values).strip()


def find_console_commands(query: str = "", limit: int = 100) -> dict[str, Any]:
    attribute_class = re.compile(
        r"\[\s*AutoRegisterConsoleCommand(?:Attribute)?\s*\]\s*"
        r"(?:(?:\[[^\]]*\])\s*)*"
        r"(?:(?:public|internal|private|sealed|static|abstract|partial)\s+)*"
        r"class\s+(\w+)",
        re.MULTILINE,
    )
    alias_pattern = re.compile(
        r"(?:Console\.)?Alias\.Get\(\s*\"([^\"]+)\"\s*,\s*\"([^\"]+)\"\s*\)"
    )
    alias_array_pattern = re.compile(r"\bstring\s*\[\]\s+(\w+)\s*=\s*\{(.*?)\}", re.DOTALL)
    commands = []
    for path in iter_files("project", {".cs"}):
        source = read_text(path)
        if source is None:
            continue
        for match in attribute_class.finditer(source):
            body = class_body(source, match.end())
            name = string_property(body, "name")
            summary = string_property(body, "summary")
            help_text = string_property(body, "help")
            aliases = [
                {"alias": alias, "target": target}
                for alias, target in alias_pattern.findall(body)
            ]
            dynamic_alias = re.search(
                r'Alias\.Get\(\s*(\w+)\s*,\s*"([^\"]*)"\s*\+\s*\1\s*\)', body
            )
            if dynamic_alias:
                variable, target_prefix = dynamic_alias.groups()
                for array_name, array_body in alias_array_pattern.findall(body):
                    if array_name != variable:
                        continue
                    for alias in re.findall(r'"((?:\\.|[^"\\])*)"', array_body):
                        aliases.append({"alias": alias, "target": target_prefix + alias})
            item = {
                "name": name or match.group(1),
                "summary": summary,
                "help": help_text[:1000],
                "implementation": match.group(1),
                "aliases": aliases,
                "path": relative(path),
            }
            if not query or query.casefold() in json.dumps(item, ensure_ascii=False).casefold():
                commands.append(item)

    commands.sort(key=lambda item: item["name"].casefold())
    return {"commands": commands[:limit], "total_commands": len(commands)}


def trace_symbol(symbol: str, scope: str, limit: int) -> dict[str, Any]:
    short_name = symbol.rsplit(".", 1)[-1].strip()
    if not short_name:
        raise ValueError("symbol must not be empty")
    pattern = re.compile(rf"\b{re.escape(short_name)}\b", re.IGNORECASE)
    declaration = re.compile(
        rf"\b(class|struct|interface|enum|delegate)\s+{re.escape(short_name)}\b|"
        rf"\b{re.escape(short_name)}\s*\([^;{{}}]*?\)\s*(?:=>|\{{)",
        re.IGNORECASE | re.DOTALL,
    )
    references = []
    for path in iter_files(scope, CODE_EXTENSIONS):
        content = read_text(path)
        if content is None:
            continue
        declaration_lines = {
            content.count("\n", 0, match.start()) + 1
            for match in declaration.finditer(content)
        }
        occurrences = []
        for line_number, line in enumerate(content.splitlines(), 1):
            if pattern.search(line):
                occurrences.append({
                    "line": line_number,
                    "declaration": line_number in declaration_lines,
                    "text": line.strip()[:320],
                })
        if occurrences:
            references.append({
                "path": relative(path),
                "declarations": sum(1 for item in occurrences if item["declaration"]),
                "reference_count": len(occurrences),
                "matches": occurrences[:8],
            })
    references.sort(key=lambda item: (
        -item["declarations"], -item["reference_count"], item["path"].casefold()
    ))
    return {
        "symbol": symbol,
        "searched_scope": scope,
        "files_with_references": len(references),
        "references": references[:limit],
    }


def safe_project_path(raw_path: str) -> Path:
    path = (PROJECT_ROOT / raw_path).resolve()
    if not path.is_relative_to(PROJECT_ROOT):
        raise ValueError("path must stay inside the LUO project")
    return path


def read_source(raw_path: str, start_line: int = 1, end_line: int = 240) -> str:
    path = safe_project_path(raw_path)
    if not path.is_file():
        raise ValueError(f"File not found: {raw_path}")
    content = read_text(path)
    if content is None:
        raise ValueError("File is too large or cannot be read as text")
    lines = content.splitlines()
    start = max(1, int(start_line))
    end = min(len(lines), max(start, int(end_line)), start + 399)
    return "\n".join(
        f"{index}: {lines[index - 1]}" for index in range(start, end + 1)
    )


def find_asset_references(raw_path: str, limit: int = 100) -> dict[str, Any]:
    guid_match = re.fullmatch(r"[0-9a-fA-F]{32}", raw_path.strip())
    if guid_match:
        guid = raw_path.lower()
        source_path = "(GUID input)"
    else:
        path = safe_project_path(raw_path)
        source_path = relative(path)
        meta_path = Path(str(path) + ".meta")
        meta = read_text(meta_path) if meta_path.is_file() else None
        match = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$", meta or "")
        if not match:
            raise ValueError(f"No Unity .meta GUID found for {raw_path}")
        guid = match.group(1).lower()

    matches = []
    for path in iter_files("assets", ASSET_REFERENCE_EXTENSIONS):
        content = read_text(path)
        if content is None:
            continue
        for line_number, line in enumerate(content.splitlines(), 1):
            if guid in line.casefold():
                matches.append({"path": relative(path), "line": line_number})
                break
    return {
        "source": source_path,
        "guid": guid,
        "referencing_assets": matches[:limit],
        "total_references": len(matches),
    }


def project_overview() -> dict[str, Any]:
    version_file = PROJECT_ROOT / "ProjectSettings" / "ProjectVersion.txt"
    version_text = read_text(version_file) if version_file.exists() else ""
    version_match = re.search(r"m_EditorVersion:\s*(\S+)", version_text or "")
    counts: dict[str, int] = {}
    total = 0
    for path in iter_files("project", {".cs"}):
        try:
            rel = path.relative_to(PROJECT_ROOT / "Assets" / "Ridah")
            group = rel.parts[0] if rel.parts else "(root)"
        except ValueError:
            group = "ExternalPackages / Packages / ProjectSettings"
        counts[group] = counts.get(group, 0) + 1
        total += 1
    return {
        "project": PROJECT_ROOT.name,
        "unity_version": version_match.group(1) if version_match else "unknown",
        "indexed_csharp_files": total,
        "code_counts": dict(sorted(counts.items())),
        "ridah_feature_roots": sorted(
            path.name for path in (PROJECT_ROOT / "Assets" / "Ridah").iterdir()
            if path.is_dir()
        ) if (PROJECT_ROOT / "Assets" / "Ridah").exists() else [],
        "console_catalog": "Assets/Ridah/RidahTools/Debug/Runtime/ConsoleCommandCatalog.cs",
        "unity_editor_tools": "Unity CLI MCP (project-pinned by .codex/config.toml)",
        "custom_tools_are_read_only": True,
    }


def working_tree() -> dict[str, Any]:
    process = subprocess.run(
        ["git", "status", "--short", "--untracked-files=all"],
        cwd=PROJECT_ROOT,
        text=True,
        encoding="utf-8",
        errors="replace",
        capture_output=True,
        timeout=10,
        check=False,
    )
    if process.returncode != 0:
        raise RuntimeError(process.stderr.strip() or "git status failed")
    return {"entries": process.stdout.splitlines(), "count": len(process.stdout.splitlines())}


def console_command_template(command_name: str, summary: str, help_text: str) -> str:
    if not re.fullmatch(r"[a-z][a-z0-9-]*", command_name):
        raise ValueError("command_name must be lowercase kebab-case")
    class_name = "".join(part.capitalize() for part in command_name.split("-")) + "ConsoleCommand"
    summary_literal = json.dumps(summary, ensure_ascii=False)
    help_literal = json.dumps(help_text, ensure_ascii=False)
    return f'''using System.Collections.Generic;
using ConsoleUtility;

namespace RidahFPS.Controllers
{{
    [AutoRegisterConsoleCommand]
    public sealed class {class_name} : IConsoleCommand
    {{
        public string name => "{command_name}";
        public string summary => {summary_literal};
        public string help => {help_literal};

        public IEnumerable<Console.Alias> aliases
        {{
            get {{ yield break; }}
        }}

        public void Execute(string[] args)
        {{
            // Implement the command here.
        }}
    }}
}}
'''


TOOLS = [
    {
        "name": "project_overview",
        "description": "Summarize LUO's Unity version, indexed C# count, Ridah feature roots and existing command/editor tooling.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "find_feature",
        "description": "Find scripts for a gameplay feature using bilingual LUO feature aliases and source/path ranking.",
        "inputSchema": {"type": "object", "properties": {"query": {"type": "string"}, "limit": {"type": "integer", "minimum": 1, "maximum": 50, "default": 20}}, "required": ["query"]},
    },
    {
        "name": "search_code",
        "description": "Search source files and return ranked file/line matches. Scopes: project, ridah, assets, external, packages, settings, console.",
        "inputSchema": {"type": "object", "properties": {"query": {"type": "string"}, "scope": {"type": "string", "enum": list(SCOPE_ROOTS), "default": "project"}, "limit": {"type": "integer", "minimum": 1, "maximum": 100, "default": 30}}, "required": ["query"]},
    },
    {
        "name": "find_console_commands",
        "description": "List AutoRegisterConsoleCommand implementations with names, summaries, help, aliases and source paths.",
        "inputSchema": {"type": "object", "properties": {"query": {"type": "string", "default": ""}, "limit": {"type": "integer", "minimum": 1, "maximum": 200, "default": 100}}},
    },
    {
        "name": "trace_symbol",
        "description": "Find a C# type or method declaration and its source references across the selected project scope.",
        "inputSchema": {"type": "object", "properties": {"symbol": {"type": "string"}, "scope": {"type": "string", "enum": list(SCOPE_ROOTS), "default": "project"}, "limit": {"type": "integer", "minimum": 1, "maximum": 100, "default": 40}}, "required": ["symbol"]},
    },
    {
        "name": "find_asset_references",
        "description": "Resolve a Unity asset/script .meta GUID and find scenes, prefabs and assets that reference it.",
        "inputSchema": {"type": "object", "properties": {"path": {"type": "string"}, "limit": {"type": "integer", "minimum": 1, "maximum": 200, "default": 100}}, "required": ["path"]},
    },
    {
        "name": "read_source",
        "description": "Read a bounded line range from a text file inside the LUO project.",
        "inputSchema": {"type": "object", "properties": {"path": {"type": "string"}, "start_line": {"type": "integer", "minimum": 1, "default": 1}, "end_line": {"type": "integer", "minimum": 1, "default": 240}}, "required": ["path"]},
    },
    {
        "name": "get_working_tree",
        "description": "Read git status only, so the agent can preserve existing LUO changes. This tool cannot stage, commit or push.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "console_command_template",
        "description": "Generate a project-compatible C# console command scaffold without writing a file.",
        "inputSchema": {"type": "object", "properties": {"command_name": {"type": "string"}, "summary": {"type": "string"}, "help_text": {"type": "string"}}, "required": ["command_name", "summary", "help_text"]},
    },
]


def call_tool(name: str, args: dict[str, Any]) -> Any:
    if name == "project_overview":
        return project_overview()
    if name == "find_feature":
        query = str(args.get("query", ""))
        return search_matches(query, "project", max(1, min(50, int(args.get("limit", 20)))))
    if name == "search_code":
        return search_matches(
            str(args.get("query", "")),
            str(args.get("scope", "project")),
            max(1, min(100, int(args.get("limit", 30)))),
        )
    if name == "find_console_commands":
        return find_console_commands(
            str(args.get("query", "")),
            max(1, min(200, int(args.get("limit", 100)))),
        )
    if name == "trace_symbol":
        return trace_symbol(
            str(args.get("symbol", "")),
            str(args.get("scope", "project")),
            max(1, min(100, int(args.get("limit", 40)))),
        )
    if name == "find_asset_references":
        return find_asset_references(
            str(args.get("path", "")),
            max(1, min(200, int(args.get("limit", 100)))),
        )
    if name == "read_source":
        return read_source(
            str(args.get("path", "")),
            int(args.get("start_line", 1)),
            int(args.get("end_line", 240)),
        )
    if name == "get_working_tree":
        return working_tree()
    if name == "console_command_template":
        return console_command_template(
            str(args.get("command_name", "")),
            str(args.get("summary", "")),
            str(args.get("help_text", "")),
        )
    raise ValueError(f"Unknown tool: {name}")


def send(message: dict[str, Any]) -> None:
    sys.stdout.write(json.dumps(message, ensure_ascii=False, separators=(",", ":")) + "\n")
    sys.stdout.flush()


def handle(request: dict[str, Any]) -> None:
    method = request.get("method", "")
    request_id = request.get("id")
    if method.startswith("notifications/"):
        return
    if method == "initialize":
        params = request.get("params") or {}
        send({"jsonrpc": "2.0", "id": request_id, "result": {
            "protocolVersion": params.get("protocolVersion", "2024-11-05"),
            "capabilities": {"tools": {"listChanged": False}},
            "serverInfo": {"name": "luo-project-index", "version": "1.0.0"},
        }})
        return
    if method == "ping":
        send({"jsonrpc": "2.0", "id": request_id, "result": {}})
        return
    if method == "tools/list":
        send({"jsonrpc": "2.0", "id": request_id, "result": {"tools": TOOLS}})
        return
    if method == "tools/call":
        params = request.get("params") or {}
        try:
            result = call_tool(str(params.get("name", "")), params.get("arguments") or {})
            output = result if isinstance(result, str) else json.dumps(result, ensure_ascii=False, indent=2)
            send({"jsonrpc": "2.0", "id": request_id, "result": {
                "content": [{"type": "text", "text": output}],
                "isError": False,
            }})
        except Exception as error:  # Return tool errors to the client without terminating stdio.
            send({"jsonrpc": "2.0", "id": request_id, "result": {
                "content": [{"type": "text", "text": str(error)}],
                "isError": True,
            }})
        return
    if method == "shutdown":
        send({"jsonrpc": "2.0", "id": request_id, "result": {}})
        return
    if request_id is not None:
        send({"jsonrpc": "2.0", "id": request_id, "error": {
            "code": -32601, "message": f"Method not found: {method}"
        }})


def main() -> None:
    if hasattr(sys.stdin, "reconfigure"):
        sys.stdin.reconfigure(encoding="utf-8")
        sys.stdout.reconfigure(encoding="utf-8")
    for raw_line in sys.stdin:
        try:
            request = json.loads(raw_line)
            if request.get("method") == "notifications/exit":
                return
            handle(request)
        except Exception as error:
            print(f"LUO MCP request error: {error}", file=sys.stderr, flush=True)


if __name__ == "__main__":
    main()
