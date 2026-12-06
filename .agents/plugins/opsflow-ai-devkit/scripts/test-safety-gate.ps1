<#
.SYNOPSIS
    Automated test suite for pre-tool-safety-gate.ps1.
.DESCRIPTION
    Executes pre-tool-safety-gate.ps1 as a subprocess with JSON payloads and verifies
    actual JSON decision outputs for positive (force_ask) and negative (allow) cases.
#>
$ErrorActionPreference = "Stop"

$gateScript = Join-Path $PSScriptRoot "pre-tool-safety-gate.ps1"
if (-not (Test-Path $gateScript)) {
    Write-Error "Safety gate script not found at $gateScript"
    exit 1
}

function Invoke-SafetyGateTest {
    param(
        [string]$Name,
        [string]$CommandLine,
        [string]$ExpectedDecision
    )

    $payload = @{
        toolCall = @{
            name = "run_command"
            args = @{
                CommandLine = $CommandLine
            }
        }
    } | ConvertTo-Json -Compress -Depth 5

    $rawOutput = $payload | powershell -NoProfile -ExecutionPolicy Bypass -File $gateScript
    $parsed = $rawOutput | ConvertFrom-Json

    if ($parsed.decision -ne $ExpectedDecision) {
        Write-Output "FAIL: [$Name] cmd='$CommandLine' expected='$ExpectedDecision' actual='$($parsed.decision)' reason='$($parsed.reason)'"
        return $false
    }

    Write-Output "PASS: [$Name] decision='$($parsed.decision)'"
    return $true
}

$testCases = @(
    # Positive tests (must require approval: force_ask)
    @{ Name = "Remove-Item"; CommandLine = "Remove-Item .\temp.txt"; Expected = "force_ask" },
    @{ Name = "Remove-Item -Recurse"; CommandLine = "Remove-Item -Path .\dist -Recurse -Force"; Expected = "force_ask" },
    @{ Name = "ri alias"; CommandLine = "ri .\old.log"; Expected = "force_ask" },
    @{ Name = "del command"; CommandLine = "del /f temp.txt"; Expected = "force_ask" },
    @{ Name = "erase command"; CommandLine = "erase old.txt"; Expected = "force_ask" },
    @{ Name = "rmdir /s"; CommandLine = "rmdir /s /q build"; Expected = "force_ask" },
    @{ Name = "rd /s"; CommandLine = "rd /s /q dist"; Expected = "force_ask" },
    @{ Name = "rm -r"; CommandLine = "rm -r ./tmp"; Expected = "force_ask" },
    @{ Name = "rm -rf"; CommandLine = "rm -rf ./node_modules"; Expected = "force_ask" },
    @{ Name = "chained deletion"; CommandLine = "Get-ChildItem && rm -rf ./tmp"; Expected = "force_ask" },
    @{ Name = "git push"; CommandLine = "git push origin main"; Expected = "force_ask" },
    @{ Name = "DROP TABLE"; CommandLine = 'psql -c "DROP TABLE users;"'; Expected = "force_ask" },

    # Negative tests (harmless read-only / test commands: allow)
    @{ Name = "Get-ChildItem"; CommandLine = "Get-ChildItem -Force"; Expected = "allow" },
    @{ Name = "Get-Content"; CommandLine = "Get-Content .\README.md -TotalCount 20"; Expected = "allow" },
    @{ Name = "dotnet test"; CommandLine = "dotnet test --no-build"; Expected = "allow" },
    @{ Name = "git status"; CommandLine = "git status -sb"; Expected = "allow" },
    @{ Name = "Select-String"; CommandLine = 'Select-String -Path .\*.md -Pattern "Remove-Item"'; Expected = "allow" }
)

$passed = 0
$failed = 0

foreach ($tc in $testCases) {
    $ok = Invoke-SafetyGateTest -Name $tc.Name -CommandLine $tc.CommandLine -ExpectedDecision $tc.Expected
    if ($ok) { $passed++ } else { $failed++ }
}

Write-Output "---"
Write-Output "Total: $($testCases.Count) | Passed: $passed | Failed: $failed"

if ($failed -gt 0) {
    exit 1
}
exit 0
