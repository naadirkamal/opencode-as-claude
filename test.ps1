# Checks the built setup in temporary folders. It does not touch your own OpenCode settings.
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'dist\OpenCode-as-Claude-Setup.exe'
$base = Join-Path ([IO.Path]::GetTempPath()) "oac-test-$PID"
$script:failed = 0

function Invoke-Setup([string]$Dir, [switch]$Uninstall) {
    $arguments = @("`"/test:$Dir`"")
    if ($Uninstall) { $arguments += '/uninstall' }
    (Start-Process $exe -ArgumentList $arguments -Wait -PassThru).ExitCode
}
function Assert-That([string]$Name, [bool]$Ok) {
    if ($Ok) { "ok    $Name" } else { "FAIL  $Name"; $script:failed++ }
}
function Get-Snapshot([string]$Dir) {
    (Get-ChildItem $Dir -Recurse -File | Where-Object { $_.Name -notlike '*.before-opencode-as-claude' } | Sort-Object FullName |
        ForEach-Object {
            # Line breaks and spaces in opencode.json may differ after removal, its content may not.
            $content = if ($_.Name -eq 'opencode.json') { [IO.File]::ReadAllText($_.FullName) -replace '\s' } else { (Get-FileHash $_.FullName).Hash }
            $_.FullName.Substring($Dir.Length) + ' ' + $content
        }) -join "`n"
}

try {
    # 1. A computer without any OpenCode settings
    $one = "$base\new user"; $c = "$one\.config\opencode"
    Assert-That 'new: installs' ((Invoke-Setup $one) -eq 0)
    $config = Get-Content "$c\opencode.json" -Raw | ConvertFrom-Json
    Assert-That 'new: default model' ($config.model -eq 'opencode/deepseek-v4.1-flash-free')
    Assert-That 'new: six safety rules for both agents' ($config.agents.build.permissions.Count -eq 6 -and $config.agents.general.permissions.Count -eq 6)
    Assert-That 'new: 8 commands, 2 agents, theme' ((Get-ChildItem "$c\commands").Count -eq 8 -and (Get-ChildItem "$c\agents").Count -eq 2 -and (Test-Path "$c\plugins\claude-style-theme\gui-experimental.cjs"))
    Assert-That 'new: skill commands' (Test-Path "$c\plugins\skill-commands\index.js")
    Assert-That 'new: humanizer with its licence' ((Test-Path "$c\skills\humanizer\SKILL.md") -and (Test-Path "$c\skills\humanizer\LICENSE"))
    $before = Get-Snapshot $c
    Assert-That 'new: installing twice changes nothing' ((Invoke-Setup $one) -eq 0 -and (Get-Snapshot $c) -eq $before)
    Assert-That 'new: uninstalls' ((Invoke-Setup $one -Uninstall) -eq 0)
    Assert-That 'new: nothing is left' (-not (Get-ChildItem $c -Recurse -File))

    # 2. A user with settings, a comment, rules and a command of their own
    $two = "$base\own settings"; $c = "$two\.config\opencode"
    New-Item -ItemType Directory -Force "$c\commands", "$c\skills\humanizer" | Out-Null
    [IO.File]::WriteAllText("$c\skills\humanizer\SKILL.md", 'my own humanizer')
    [IO.File]::WriteAllText("$c\opencode.json", "{`n  // my comment`n  `"model`": `"some/model`",`n  `"agents`": { `"build`": { `"permissions`": [] } },`n  `"mcp`": { `"servers`": {} }`n}`n")
    [IO.File]::WriteAllText("$c\AGENTS.md", "# Mine`r`n`r`nMy rule.`r`n")
    [IO.File]::WriteAllText("$c\commands\fix.md", 'my own fix')
    $before = Get-Snapshot $c
    Assert-That 'own: installs' ((Invoke-Setup $two) -eq 0)
    $text = Get-Content "$c\opencode.json" -Raw
    Assert-That 'own: comment and servers stay' ($text.Contains('// my comment') -and $text.Contains('"servers"'))
    Assert-That 'own: own permissions stay' ($text.Contains('"build": { "permissions": [] }'))
    Assert-That 'own: own command stays' ((Get-Content "$c\commands\fix.md" -Raw) -eq 'my own fix')
    Assert-That 'own: own skill is not mixed' ((Get-ChildItem "$c\skills\humanizer").Count -eq 1)
    Assert-That 'own: own rules stay' ((Get-Content "$c\AGENTS.md" -Raw).Contains('My rule.'))
    Assert-That 'own: settings are backed up' (Test-Path "$c\opencode.json.before-opencode-as-claude")
    Assert-That 'own: uninstalls' ((Invoke-Setup $two -Uninstall) -eq 0)
    Assert-That 'own: everything is as before' ((Get-Snapshot $c) -eq $before)

    # 3. Files that were changed after the setup
    $three = "$base\changed later"; $c = "$three\.config\opencode"
    Invoke-Setup $three | Out-Null
    Add-Content "$c\commands\test.md" 'my change'
    Add-Content "$c\AGENTS.md" "## Memory`n- keep me"
    Assert-That 'changed: uninstalls' ((Invoke-Setup $three -Uninstall) -eq 0)
    Assert-That 'changed: changed command stays' ((Get-Content "$c\commands\test.md" -Raw).Contains('my change'))
    $rules = Get-Content "$c\AGENTS.md" -Raw
    Assert-That 'changed: memory stays, kit rules go' ($rules.Contains('- keep me') -and -not $rules.Contains('opencode-as-claude'))

    # 4. Settings that cannot be read must not be damaged
    $four = "$base\broken"; $c = "$four\.config\opencode"
    New-Item -ItemType Directory -Force $c | Out-Null
    [IO.File]::WriteAllText("$c\opencode.json", '{ "model": ')
    Assert-That 'broken: reports a problem' ((Invoke-Setup $four) -gt 0)
    Assert-That 'broken: file is not changed' ([IO.File]::ReadAllText("$c\opencode.json") -eq '{ "model": ')
}
finally { if (Test-Path $base) { Remove-Item $base -Recurse -Force } }

if ($script:failed) { "$($script:failed) checks failed"; exit 1 }
'All checks passed'
