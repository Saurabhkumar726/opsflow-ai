$ErrorActionPreference = "Stop"
$rawInput = [Console]::In.ReadToEnd()

# Non-destructive post-edit check hook.
# Returns {} to leave tool output untouched unless a local check is needed.
Write-Output '{}'
