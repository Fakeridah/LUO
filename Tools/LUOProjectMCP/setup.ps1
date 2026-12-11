$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$pythonLauncher = Get-Command py -ErrorAction SilentlyContinue
$python = Get-Command python -ErrorAction SilentlyContinue

if ($pythonLauncher) {
    $pythonCommand = $pythonLauncher.Source
    $pythonArgs = @('-3', '-u', 'Tools/LUOProjectMCP/server.py')
    $versionOutput = & $pythonCommand -3 -c 'import sys; print("%d.%d" % sys.version_info[:2])'
} elseif ($python) {
    $pythonCommand = $python.Source
    $pythonArgs = @('-u', 'Tools/LUOProjectMCP/server.py')
    $versionOutput = & $pythonCommand -c 'import sys; print("%d.%d" % sys.version_info[:2])'
} else {
    throw 'Install Python 3.9 or later, then run this setup script again.'
}

$versionParts = $versionOutput.Trim().Split('.')
if ([int]$versionParts[0] -lt 3 -or ([int]$versionParts[0] -eq 3 -and [int]$versionParts[1] -lt 9)) {
    throw "Python 3.9 or later is required. Found $versionOutput."
}

$unity = Get-Command unity -ErrorAction SilentlyContinue
if ($unity) {
    & $unity.Source mcp configure codex --local --project-path $projectRoot --yes
    if ($LASTEXITCODE -ne 0) {
        throw 'Unity CLI could not configure the project-local Unity Editor MCP. The code-search MCP was not configured.'
    }
} else {
    Write-Warning 'Unity CLI was not found. The LUO code-search MCP will be configured; install Unity CLI later to add live Editor tools.'
}

$codexDirectory = Join-Path $projectRoot '.codex'
New-Item -ItemType Directory -Path $codexDirectory -Force | Out-Null
$configPath = Join-Path $codexDirectory 'config.toml'
$config = if (Test-Path -LiteralPath $configPath) {
    [System.IO.File]::ReadAllText($configPath)
} else {
    ''
}

$escapedRoot = $projectRoot.Replace('\', '\\').Replace('"', '\"')
$escapedPython = $pythonCommand.Replace('\', '\\').Replace('"', '\"')
$argsText = ($pythonArgs | ForEach-Object { '"' + $_.Replace('\', '\\').Replace('"', '\"') + '"' }) -join ', '
$entry = @"
[mcp_servers.luo_project]
command = "$escapedPython"
args = [$argsText]
cwd = "$escapedRoot"
startup_timeout_sec = 20
"@

$entryPattern = '(?ms)^\[mcp_servers\.luo_project\]\s*\r?\n.*?(?=^\[|\z)'
if ([regex]::IsMatch($config, $entryPattern)) {
    $entryRegex = [regex]::new($entryPattern)
    $config = $entryRegex.Replace($config, $entry.TrimEnd() + "`r`n`r`n", 1)
} else {
    $config = $config.TrimEnd() + "`r`n`r`n" + $entry
}

[System.IO.File]::WriteAllText($configPath, $config, [System.Text.UTF8Encoding]::new($false))
Write-Host "LUO MCP configured for: $projectRoot"
Write-Host "Config (local, not for GitHub): $configPath"
Write-Host 'Restart Codex, open this project, then type /mcp to confirm luo_project is listed.'
