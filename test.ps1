# Checks the built setup in temporary folders. It does not touch your own OpenCode settings.
# To check the Obscura part too, pass a copy of obscura-x86_64-windows.zip, or "download" to fetch it.
param([string]$Obscura)
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'dist\OpenCode-as-Claude-Setup.exe'
$base = Join-Path ([IO.Path]::GetTempPath()) "oac-test-$PID"
$script:failed = 0

function Invoke-Setup([string]$Dir, [switch]$Uninstall, [string]$Extra) {
    $arguments = @("`"/test:$Dir`"")
    if ($Uninstall) { $arguments += '/uninstall' }
    if ($Extra) { $arguments += "`"$Extra`"" }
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

    # 5. Obscura
    if ($Obscura) {
        $option = if ($Obscura -eq 'download') { '/obscura' } else { "/obscura:$((Resolve-Path $Obscura).Path)" }
        $five = "$base\obscura"; $c = "$five\.config\opencode"; $o = "$five\OpenCodeAsClaude\obscura"
        Assert-That 'obscura: installs' ((Invoke-Setup $five -Extra $option) -eq 0)
        $entry = (Get-Content "$c\opencode.json" -Raw | ConvertFrom-Json).mcp.servers.obscura
        Assert-That 'obscura: entry points to the program' ((Test-Path $entry.command[0]) -and $entry.command[1] -eq 'mcp')
        Assert-That 'obscura: program starts' ((& "$o\obscura.exe" --version) -like 'obscura *')
        Assert-That 'obscura: browsing rule' ((Get-Content "$c\AGENTS.md" -Raw).Contains('OBSCURA FIRST'))
        Assert-That 'obscura: no download is left' (-not (Get-ChildItem "$five\OpenCodeAsClaude" | Where-Object Name -match 'part|new'))
        $before = Get-Snapshot $c
        Assert-That 'obscura: installing twice changes nothing' ((Invoke-Setup $five -Extra $option) -eq 0 -and (Get-Snapshot $c) -eq $before)
        Assert-That 'obscura: uninstalls' ((Invoke-Setup $five -Uninstall) -eq 0 -and -not (Test-Path $o) -and -not (Get-ChildItem $c -Recurse -File))

        $six = "$base\own obscura"; $c = "$six\.config\opencode"
        New-Item -ItemType Directory -Force $c | Out-Null
        [IO.File]::WriteAllText("$c\opencode.json", "{`n  `"mcp`": { `"servers`": { `"obscura`": { `"type`": `"local`", `"command`": [`"mine`"] } } }`n}`n")
        $before = Get-Snapshot $c
        Assert-That 'own obscura: is kept' ((Invoke-Setup $six -Extra $option) -eq 0 -and (Get-Content "$c\opencode.json" -Raw).Contains('"mine"') -and -not (Test-Path "$six\OpenCodeAsClaude\obscura"))
        Assert-That 'own obscura: everything is as before' ((Invoke-Setup $six -Uninstall) -eq 0 -and (Get-Snapshot $c) -eq $before)
    }

    # 6. A download that is not the expected file
    $seven = "$base\tampered"; $c = "$seven\.config\opencode"
    New-Item -ItemType Directory -Force $seven | Out-Null
    [IO.File]::WriteAllText("$seven\fake.zip", 'not obscura')
    Assert-That 'tampered: reports a problem' ((Invoke-Setup $seven -Extra "/obscura:$seven\fake.zip") -eq 1)
    Assert-That 'tampered: nothing is installed or connected' (-not (Test-Path "$seven\OpenCodeAsClaude\obscura") -and -not (Get-Content "$c\opencode.json" -Raw).Contains('obscura') -and -not (Get-Content "$c\AGENTS.md" -Raw).Contains('OBSCURA FIRST'))
}
finally { if (Test-Path $base) { Remove-Item $base -Recurse -Force } }

if ($script:failed) { "$($script:failed) checks failed"; exit 1 }
'All checks passed'
