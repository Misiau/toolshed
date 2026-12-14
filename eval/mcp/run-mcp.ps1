<#
.SYNOPSIS
  Eval wyboru narzędzia w serwerze MCP ToolShed (S07, R3). Każde pytanie z pytania.csv idzie do harnessu bez okna,
  z serwerem toolshed podłączonym jak w S06 (R1). Ocena deterministyczna: czy w transkrypcie jest wywołanie
  oczekiwanego narzędzia, czy nie ma zakazanych i czy argumenty zawierają oczekiwany fragment.

.EXAMPLE
  .\eval\mcp\run-mcp.ps1 -Harness claude -McpConfig C:\sciezka\mcp.json -Runs 3 -Label opis-v1
  .\eval\mcp\run-mcp.ps1 -Harness codex -Runs 3 -Label opis-v1
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('codex', 'opencode', 'claude', 'gemini', 'custom')][string]$Harness,
    [int]$Runs = 3,
    [string]$Label = 'v1',
    [string]$Model = '',
    [string]$McpConfig = '',
    [string]$Command = '',
    [string]$Questions = '',
    [int]$TimeoutMin = 5
)

$ErrorActionPreference = 'Continue'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Questions) { $Questions = Join-Path $PSScriptRoot 'pytania.csv' }
$outDir = Join-Path $repo 'eval\wyniki'
$logDir = Join-Path $outDir (Join-Path 'logi' "mcp-$Label")
New-Item -ItemType Directory -Force $logDir | Out-Null
$csv = Join-Path $outDir "mcp-$Label.csv"
$work = Join-Path $env:TEMP 'toolshed-eval'
New-Item -ItemType Directory -Force $work | Out-Null
if ($Harness -eq 'custom' -and -not $Command) { throw 'Dla -Harness custom podaj -Command z {PROMPT_FILE}.' }

function Get-AgentLine([string]$promptFile) {
    $m = ''; if ($Model) { $m = "-m '$Model'" }
    $p = "(Get-Content -Raw -Encoding UTF8 '$promptFile')"
    switch ($Harness) {
        'codex'    { return "codex exec --json $m $p" }
        'opencode' { return "opencode run --standalone --format json --auto $m $p" }
        'claude'   {
            $cm = ''; if ($Model) { $cm = "--model '$Model'" }
            $mc = ''; if ($McpConfig) { $mc = "--mcp-config '$((Resolve-Path $McpConfig).Path)'" }
            return "claude -p --output-format stream-json --verbose --allowedTools 'mcp__toolshed__*' $mc $cm $p"
        }
        'gemini'   { return "gemini --yolo --output-format stream-json $m -p $p" }
        'custom'   { return $Command.Replace('{PROMPT_FILE}', $promptFile) }
    }
}

# Wywołanie narzędzia w transkrypcie JSON: "name": "...get_quote" (Claude Code) albo "tool": "...get_quote" (Codex, OpenCode).
function Test-Called([string]$log, [string]$tool) {
    return [regex]::IsMatch($log, '"(name|tool)"\s*:\s*"[^"]*' + [regex]::Escape($tool) + '"')
}

if (-not (Test-Path $csv)) { 'label,harness,model,id,run,pass,expected_called,forbidden_called,argument_ok,seconds' | Out-File -Encoding utf8 $csv }

$rows = @()
foreach ($q in (Import-Csv -Delimiter ';' -Encoding UTF8 $Questions)) {
    $prompt = ($q.pytanie + "`n`nOdpowiedz krótko. Korzystaj z narzędzi serwera toolshed, jeśli są potrzebne.").Replace('"', "'")
    for ($run = 1; $run -le $Runs; $run++) {
        $tag = "$($q.id)-$run"
        $promptFile = Join-Path $work "mcp-$Label-$tag.prompt.md"
        [IO.File]::WriteAllText($promptFile, $prompt, (New-Object Text.UTF8Encoding $false))
        $agentScript = Join-Path $work "mcp-$Label-$tag.agent.ps1"
        [IO.File]::WriteAllText($agentScript, (Get-AgentLine $promptFile), (New-Object Text.UTF8Encoding $true))
        $logFile = Join-Path $logDir "$tag.jsonl"
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $proc = Start-Process powershell.exe -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $agentScript `
            -WorkingDirectory $repo -RedirectStandardOutput $logFile -RedirectStandardError "$logFile.err" -PassThru -NoNewWindow
        if (-not $proc.WaitForExit($TimeoutMin * 60 * 1000)) { & taskkill.exe /T /F /PID $proc.Id 2>$null | Out-Null }
        $seconds = [int]$sw.Elapsed.TotalSeconds
        $log = ''; if (Test-Path $logFile) { $log = Get-Content -Raw -Encoding UTF8 $logFile }

        $expected = $q.oczekiwane.Trim()
        if ($expected -eq '-') { $expectedOk = $true } else { $expectedOk = Test-Called $log $expected }
        $forbidden = @($q.zakazane -split '\|' | Where-Object { $_ } | Where-Object { Test-Called $log $_ })
        $argOk = (-not $q.argument) -or $log.Contains($q.argument)
        $pass = $expectedOk -and ($forbidden.Count -eq 0) -and $argOk
        $rows += [pscustomobject]@{ id = $q.id; pass = $pass }
        ('{0},{1},{2},{3},{4},{5},{6},"{7}",{8},{9}' -f $Label, $Harness, $Model, $q.id, $run, $pass, $expectedOk, ($forbidden -join ';'), $argOk, $seconds) |
            Out-File -Append -Encoding utf8 $csv
        $color = 'Red'; if ($pass) { $color = 'Green' }
        Write-Host ("{0,-6} pass={1} oczekiwane={2} zakazane={3} argument={4} {5}s" -f $tag, $pass, $expectedOk, ($forbidden -join ';'), $argOk, $seconds) -ForegroundColor $color
    }
}

Write-Host "`nPodsumowanie (mcp-$Label, k=$Runs):" -ForegroundColor Cyan
$rows | Group-Object id | ForEach-Object {
    $ok = @($_.Group | Where-Object { $_.pass }).Count
    "  {0,-4} {1}/{2}, pass^{2}: {3}" -f $_.Name, $ok, $_.Count, ($ok -eq $_.Count)
}
Write-Host "Wyniki: $csv   Transkrypty: $logDir"
