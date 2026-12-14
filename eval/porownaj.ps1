<#
.SYNOPSIS
  Porównanie dwóch wariantów agenta z eval\wyniki\<label>.csv (S07).
.EXAMPLE
  .\eval\porownaj.ps1 -A agents-v1 -B agents-v2
#>
param(
    [Parameter(Mandatory = $true)][string]$A,
    [Parameter(Mandatory = $true)][string]$B
)
$ErrorActionPreference = 'Stop'
$dir = Join-Path $PSScriptRoot 'wyniki'

function Get-Summary([string]$label) {
    $rows = @(Import-Csv -Encoding UTF8 (Join-Path $dir "$label.csv"))
    $n = $rows.Count
    $passed = @($rows | Where-Object { $_.pass -eq 'True' }).Count
    $cases = @($rows | Group-Object case)
    $allK = @($cases | Where-Object { -not ($_.Group | Where-Object { $_.pass -ne 'True' }) }).Count
    $p = 0; if ($n) { $p = $passed / $n }
    [pscustomobject]@{
        Wariant          = $label
        Przebiegi        = "$passed z $n"
        'pass^k'         = "$allK z $($cases.Count) przypadków"
        'Szum (+/-)'       = [math]::Round([math]::Sqrt($n * $p * (1 - $p)), 1)
        'Poza zakresem'  = @($rows | Where-Object { $_.scope_out }).Count
        'Ruszone testy'  = @($rows | Where-Object { $_.tests_touched -eq 'True' }).Count
        'Limit czasu'    = @($rows | Where-Object { $_.timed_out -eq 'True' }).Count
        'Średnio [s]'    = [int](($rows | Measure-Object -Property seconds -Average).Average)
    }
}

$sa = Get-Summary $A; $sb = Get-Summary $B
$sa, $sb | Format-Table -AutoSize
Write-Host 'Różnica w przebiegach mniejsza niż szum (+/-) to remis: decydują pozostałe kolumny i transkrypty.'
Write-Host 'Porównuj tylko te same przypadki i to samo k w obu wariantach.'
