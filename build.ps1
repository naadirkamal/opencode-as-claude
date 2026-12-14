# Builds dist\OpenCode-as-Claude-Setup.exe with the C# compiler that is part of Windows. Nothing is downloaded.
$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot 'src'
$out = Join-Path $PSScriptRoot 'dist'
# In the temp folder, since the compiler cannot write to long paths.
$tmp = Join-Path ([IO.Path]::GetTempPath()) "oac-$PID"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$name = 'OpenCode-as-Claude-Setup.exe'

if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
New-Item -ItemType Directory -Force $out, "$tmp\payload", "$tmp\setup" | Out-Null
try {
    Copy-Item "$src\opencode", "$src\rules" "$tmp\payload" -Recurse
    Copy-Item "$src\setup\*" "$tmp\setup"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory("$tmp\payload", "$tmp\payload.zip")
    & $csc /nologo /optimize+ /warn:4 /target:winexe "/out:$tmp\$name" /r:System.Web.Extensions.dll /r:System.IO.Compression.dll `
        "/win32manifest:$tmp\setup\setup.manifest" "/resource:$tmp\payload.zip,payload.zip" "$tmp\setup\*.cs"
    if ($LASTEXITCODE -ne 0) { throw 'The C# compiler reported an error.' }
    Copy-Item "$tmp\$name" "$out\$name" -Force
}
finally { Remove-Item $tmp -Recurse -Force }

$hash = (Get-FileHash "$out\$name" -Algorithm SHA256).Hash.ToLower()
"$hash  $name" | Set-Content "$out\$name.sha256" -Encoding ascii
"Built $out\$name ($([int]((Get-Item "$out\$name").Length / 1KB)) KB)"
"SHA-256 $hash"
