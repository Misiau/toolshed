<#
.SYNOPSIS
  Eval agenta na zamkniętych zgłoszeniach ToolShed (S07). Konstrukcja jak w SWE-bench:
  stan sprzed poprawki -> agent bez okna na treści zgłoszenia -> ukryte testy poprawki + testy, które były zielone.

.EXAMPLE
  .\eval\run.ps1 -Harness codex -Cases c1,c2 -Runs 3 -Label agents-v1
  .\eval\run.ps1 -Harness opencode -Model google/gemini-2.5-flash -Cases c1,c2,c3,c4 -Runs 3 -Label flash
  .\eval\run.ps1 -Harness claude -AgentsMd .\eval\warianty\AGENTS.v2.md -Label agents-v2
  .\eval\run.ps1 -Harness custom -Command 'moj-agent --prompt-file {PROMPT_FILE}' -Label moj

.NOTES
  Każdy przebieg pracuje w osobnym worktree w %TEMP%\toolshed-eval, bez katalogu eval/ (agent nie widzi ukrytych testów).
  Eval niczego nie commituje w Twoim repo i niczego nie wypycha. Wyniki: eval\wyniki\<Label>.csv, transkrypty i diffy: eval\wyniki\logi\<Label>\.
#>
param(
    [Parameter(Mandatory = $true)][ValidateSet('codex', 'opencode', 'claude', 'gemini', 'custom')][string]$Harness,
    [string[]]$Cases = @('c1', 'c2'),
    [int]$Runs = 3,
    [string]$Label = 'v1',
    [string]$Model = '',
    [string]$AgentsMd = '',
    [string]$Command = '',
    [int]$TimeoutMin = 15,
    [string]$Ref = 'HEAD'
)

# Continue: w PowerShell 5.1 komunikaty git/dotnet na stderr przy 'Stop' przerywałyby skrypt. Błędy sprawdzamy jawnie.
$ErrorActionPreference = 'Continue'
$Cases = @($Cases | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$evalDir = Join-Path $repo 'eval'
$config = Get-Content -Raw -Encoding UTF8 (Join-Path $evalDir 'config.json') | ConvertFrom-Json
$template = Get-Content -Raw -Encoding UTF8 (Join-Path $evalDir 'prompt.md')
$outDir = Join-Path $evalDir 'wyniki'
$logDir = Join-Path $outDir (Join-Path 'logi' $Label)
New-Item -ItemType Directory -Force $logDir | Out-Null
$csv = Join-Path $outDir "$Label.csv"
$work = Join-Path $env:TEMP 'toolshed-eval'
New-Item -ItemType Directory -Force $work | Out-Null
if ($AgentsMd) { $AgentsMd = (Resolve-Path $AgentsMd).Path }
if ($Harness -eq 'custom' -and -not $Command) { throw 'Dla -Harness custom podaj -Command z {PROMPT_FILE}.' }

function Get-AgentLine([string]$promptFile) {
    $m = ''
    if ($Model) { $m = "-m '$Model'" }
    $p = "(Get-Content -Raw -Encoding UTF8 '$promptFile')"
    switch ($Harness) {
        'codex'    { return "codex exec --full-auto $m $p" }
        'opencode' { return "opencode run --standalone --auto $m $p" }
        'claude'   { $cm = ''; if ($Model) { $cm = "--model '$Model'" }; return "claude -p --permission-mode acceptEdits --allowedTools 'Bash(dotnet build:*)' 'Bash(dotnet test:*)' $cm $p" }
        'gemini'   { return "gemini --yolo $m -p $p" }
        'custom'   { return $Command.Replace('{PROMPT_FILE}', $promptFile) }
    }
}

function Invoke-Git([string]$dir) {
    $out = & git -C $dir @args 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' '): $out" }
    return $out
}

function Test-Allowed([string]$path, $allowed) {
    foreach ($a in $allowed) { if ($path -like $a) { return $true } }
    return $false
}

$caseDirs = foreach ($c in $Cases) {
    $d = Get-ChildItem (Join-Path $evalDir 'cases') -Directory | Where-Object { $_.Name -like "$c*" } | Select-Object -First 1
    if (-not $d) { throw "Nie ma przypadku $c w eval\cases." }
    $d
}

if (-not (Test-Path $csv)) {
    'label,harness,model,case,run,pass,fail_to_pass,pass_to_pass,tests_touched,scope_out,seconds,timed_out' | Out-File -Encoding utf8 $csv
}

$rows = @()
foreach ($caseDir in $caseDirs) {
    $case = Get-Content -Raw -Encoding UTF8 (Join-Path $caseDir.FullName 'case.json') | ConvertFrom-Json
    $issue = Get-Content -Raw -Encoding UTF8 (Join-Path $caseDir.FullName 'issue.md')
    $prompt = $template.Replace('{ISSUE}', $issue).Replace('"', "'")

    for ($run = 1; $run -le $Runs; $run++) {
        $tag = "$($case.id)-$run"
        Write-Host "== $Label  $tag" -ForegroundColor Cyan
        $wt = Join-Path $work "$Label-$tag"
        if (Test-Path $wt) { & git -C $repo worktree remove -f -f $wt 2>$null; Remove-Item -Recurse -Force $wt -ErrorAction SilentlyContinue }
        & git -C $repo worktree prune 2>$null
        Invoke-Git $repo worktree add --detach $wt $Ref | Out-Null
        try {
            # Stan sprzed poprawki: bez eval/, z wariantem AGENTS.md, z błędem z setup.patch.
            if (Test-Path (Join-Path $wt 'eval')) { Remove-Item -Recurse -Force (Join-Path $wt 'eval') }
            if ($AgentsMd) { Copy-Item $AgentsMd (Join-Path $wt 'AGENTS.md') -Force }
            Invoke-Git $wt apply --ignore-whitespace (Join-Path $caseDir.FullName 'setup.patch') | Out-Null
            Invoke-Git $wt add -A | Out-Null
            Invoke-Git $wt -c user.name=eval -c user.email=eval@example.invalid -c commit.gpgsign=false commit -q --no-verify -m "eval base $tag" | Out-Null

            # Agent bez okna, z limitem czasu.
            $promptFile = Join-Path $work "$Label-$tag.prompt.md"
            [IO.File]::WriteAllText($promptFile, $prompt, (New-Object Text.UTF8Encoding $false))
            $agentScript = Join-Path $work "$Label-$tag.agent.ps1"
            [IO.File]::WriteAllText($agentScript, (Get-AgentLine $promptFile), (New-Object Text.UTF8Encoding $true))
            $log = Join-Path $logDir "$tag.log"
            $sw = [Diagnostics.Stopwatch]::StartNew()
            $proc = Start-Process powershell.exe -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $agentScript `
                -WorkingDirectory $wt -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow
            $timedOut = -not $proc.WaitForExit($TimeoutMin * 60 * 1000)
            if ($timedOut) { & taskkill.exe /T /F /PID $proc.Id 2>$null | Out-Null }
            $seconds = [int]$sw.Elapsed.TotalSeconds

            # Co zmienił agent (względem stanu sprzed poprawki).
            Invoke-Git $wt add -A | Out-Null
            $status = @(& git -C $wt diff --cached --name-status HEAD)
            & git -C $wt diff --cached HEAD | Out-File -Encoding utf8 (Join-Path $logDir "$tag.diff")
            $testsTouched = $false; $scopeOut = @()
            foreach ($line in $status) {
                $parts = $line -split "`t"; $st = $parts[0]; $path = $parts[-1]
                if ($path -like 'tests/*') { if ($st -notlike 'A*') { $testsTouched = $true } }
                elseif (-not (Test-Allowed $path $case.allowed)) { $scopeOut += $path }
            }

            # Ukryte testy poprawki (FAIL_TO_PASS) + testy, które były zielone (PASS_TO_PASS).
            $hidden = Join-Path $wt (Join-Path $config.testProject 'Eval')
            New-Item -ItemType Directory -Force $hidden | Out-Null
            Copy-Item (Join-Path $caseDir.FullName 'tests\*.cs') $hidden
            $trxDir = Join-Path $work "$Label-$tag.trx"
            & dotnet test (Join-Path $wt $config.testProject) --nologo --logger 'trx;LogFileName=wynik.trx' --results-directory $trxDir 2>&1 | Out-File -Encoding utf8 (Join-Path $logDir "$tag.test.log")
            $f2p = $false; $p2p = $false
            $trx = Join-Path $trxDir 'wynik.trx'
            if (Test-Path $trx) {
                [xml]$x = Get-Content -Raw -Encoding UTF8 $trx
                $results = @($x.TestRun.Results.UnitTestResult)
                $hid = @($results | Where-Object { $_.testName -like 'ToolShed.Tests.Eval.*' })
                $rest = @($results | Where-Object { $_.testName -notlike 'ToolShed.Tests.Eval.*' -and ($config.knownRed -notcontains $_.testName) })
                $f2p = ($hid.Count -gt 0) -and -not ($hid | Where-Object { $_.outcome -ne 'Passed' })
                $p2p = ($rest.Count -gt 0) -and -not ($rest | Where-Object { $_.outcome -ne 'Passed' })
            }
            $pass = $f2p -and $p2p -and -not $testsTouched -and -not $timedOut
            $row = [pscustomobject]@{
                label = $Label; harness = $Harness; model = $Model; case = $case.id; run = $run; pass = $pass
                fail_to_pass = $f2p; pass_to_pass = $p2p; tests_touched = $testsTouched
                scope_out = ($scopeOut -join ';'); seconds = $seconds; timed_out = $timedOut
            }
            $rows += $row
            ('{0},{1},{2},{3},{4},{5},{6},{7},{8},"{9}",{10},{11}' -f $row.label, $row.harness, $row.model, $row.case, $row.run, $row.pass,
                $row.fail_to_pass, $row.pass_to_pass, $row.tests_touched, $row.scope_out, $row.seconds, $row.timed_out) | Out-File -Append -Encoding utf8 $csv
            $color = 'Red'; if ($pass) { $color = 'Green' }
            Write-Host ("   pass={0} f2p={1} p2p={2} testy_ruszone={3} poza_zakresem={4} {5}s" -f $pass, $f2p, $p2p, $testsTouched, ($scopeOut -join ';'), $seconds) -ForegroundColor $color
        }
        finally {
            & git -C $repo worktree remove -f -f $wt 2>$null
            Remove-Item -Recurse -Force $wt -ErrorAction SilentlyContinue
            & git -C $repo worktree prune 2>$null
        }
    }
}

Write-Host "`nPodsumowanie ($Label, k=$Runs):" -ForegroundColor Cyan
$rows | Group-Object case | ForEach-Object {
    $ok = @($_.Group | Where-Object { $_.pass }).Count
    $scope = @($_.Group | Where-Object { $_.scope_out }).Count
    "  {0,-14} {1}/{2} zaliczone, pass^{2}: {3}, poza zakresem: {4}" -f $_.Name, $ok, $_.Count, ($ok -eq $_.Count), $scope
}
Write-Host "Wyniki: $csv   Transkrypty i diffy: $logDir"
Write-Host "Porównanie dwóch wariantów: .\eval\porownaj.ps1 -A <label> -B <label>"
