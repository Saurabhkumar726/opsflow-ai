<#
.SYNOPSIS
    PreToolUse safety gate for OpsFlow AI Development Toolkit.
.DESCRIPTION
    Inspects run_command tool calls and requires explicit user approval (force_ask)
    for GitHub push/merge, destructive database operations, production Azure
    deployments, and destructive shell/PowerShell file or directory deletions.
#>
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

$cmd = ""
if ($payload.toolCall -and $payload.toolCall.args -and $payload.toolCall.args.CommandLine) {
    $cmd = [string]$payload.toolCall.args.CommandLine
}

$blockedPatterns = @(
    # GitHub & PR approval gates
    @{ Pattern = '(?i)\bgit\s+push\b'; Reason = 'GitHub push requires explicit user approval.' },
    @{ Pattern = '(?i)\bgit\s+merge\b'; Reason = 'GitHub/branch merge requires explicit user approval.' },
    @{ Pattern = '(?i)\bgh\s+pr\s+merge\b'; Reason = 'Pull request merge requires explicit user approval.' },

    # Destructive database operations
    @{ Pattern = '(?i)\b(DROP\s+TABLE|DROP\s+DATABASE|TRUNCATE\s+TABLE)\b'; Reason = 'Destructive database operation requires explicit user approval.' },

    # Production Azure deployments
    @{ Pattern = '(?i)\b(az\s+deployment|az\s+webapp\s+deploy|az\s+containerapp\s+up).*prod'; Reason = 'Production Azure deployment requires explicit user approval.' },

    # Recursive file/directory deletion (checked before general deletion for specific reason)
    @{ Pattern = '(?i)(?:^|[;&|(\r\n]\s*|\bpowershell\b[^\r\n]*?\s)\bRemove-Item\b[^\r\n;|&]*\s-(?:Recurse|r)\b'; Reason = 'Recursive PowerShell deletion (Remove-Item -Recurse) requires explicit user approval.' },
    @{ Pattern = '(?i)(?:^|[;&|(\r\n]\s*|\bcmd\s+/c\s+|\bpowershell\b[^\r\n]*?\s)\brm\s+-[a-zA-Z]*r[a-zA-Z]*\b'; Reason = 'Recursive shell deletion (rm -r / rm -rf) requires explicit user approval.' },
    @{ Pattern = '(?i)(?:^|[;&|(\r\n]\s*|\bcmd\s+/c\s+)\b(?:rmdir|rd)\s+/s\b'; Reason = 'Recursive directory deletion (rmdir /s or rd /s) requires explicit user approval.' },

    # General file/directory deletion commands and PowerShell aliases
    @{ Pattern = '(?i)(?:^|[;&|(\r\n]\s*|\bcmd\s+/c\s+|\bpowershell\b[^\r\n]*?\s)(?:Remove-Item|ri|del|erase|rmdir|rd|rm)\b'; Reason = 'File or directory deletion command requires explicit user approval.' }
)

foreach ($rule in $blockedPatterns) {
    if ($cmd -match $rule.Pattern) {
        $response = @{
            decision = "force_ask"
            reason   = $rule.Reason
        } | ConvertTo-Json -Compress
        Write-Output $response
        exit 0
    }
}

Write-Output '{"decision":"allow"}'
