$ErrorActionPreference = "Stop"
$rawInput = [Console]::In.ReadToEnd()

if ([string]::IsNullOrWhiteSpace($rawInput)) {
    Write-Output '{"decision":"allow"}'
    exit 0
}

try {
    $payload = $rawInput | ConvertFrom-Json
} catch {
    Write-Output '{"decision":"allow"}'
    exit 0
}

if ($payload.continuationActive -eq $true -or $payload.terminationReason -ne "NO_TOOL_CALL") {
    Write-Output '{"decision":"allow"}'
    exit 0
}

Write-Output '{"decision":"allow"}'
