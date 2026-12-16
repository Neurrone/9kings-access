# Builds Loadstar for the Windows game and stages it, with Prism, into vendor/windows/.
# The game's Windows build is x64 (it runs under emulation on Windows on Arm), so Loadstar is built
# for x86_64-pc-windows-msvc whatever the machine. Prism is the release prism.dll for the tag
# Loadstar pins (PINNED_TAG in crates/loadstar-speech/src/backends/prism.rs), fetched with
# Loadstar's own tools/fetch-prism.ps1. Loadstar finds prism.dll beside itself.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/windows/build-loadstar.ps1
#
# The source is external/loadstar (gitignored), the same clone and branch the Mac script builds.
# Cargo's output goes to a folder on C:, because the shared Documents folder cannot hold it.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$src = Join-Path $repo 'external\loadstar'
$out = Join-Path $repo 'vendor\windows'
if (-not (Test-Path $src)) { throw "no Loadstar source at $src" }
New-Item -ItemType Directory -Force $out | Out-Null

$target = 'x86_64-pc-windows-msvc'
$env:CARGO_TARGET_DIR = Join-Path $env:LOCALAPPDATA 'NineKingsAccess\loadstar-target'
Push-Location $src
try {
    rustup target add $target | Out-Null
    cargo build --release --target $target -p loadstar-ffi
    if ($LASTEXITCODE -ne 0) { throw "cargo build failed" }
} finally { Pop-Location }
Copy-Item (Join-Path $env:CARGO_TARGET_DIR "$target\release\loadstar.dll") $out -Force

$pinned = Select-String -Path (Join-Path $src 'crates\loadstar-speech\src\backends\prism.rs') -Pattern 'PINNED_TAG: &str = "(v[\d.]+)"' |
    Select-Object -First 1 | ForEach-Object { $_.Matches[0].Groups[1].Value }
if (-not $pinned) { throw "could not read Prism's pinned tag from Loadstar" }
# As Loadstar's tools/fetch-prism.ps1 does, without its check against the Prism submodule, which
# this clone does not check out.
$tmp = Join-Path ([IO.Path]::GetTempPath()) "ninekings-prism-$pinned"
New-Item -ItemType Directory -Force $tmp | Out-Null
$zip = Join-Path $tmp 'prism-windows-x64.zip'
Invoke-WebRequest -Uri "https://github.com/ethindp/prism/releases/download/$pinned/prism-windows-x64.zip" -OutFile $zip
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entry = $archive.Entries | Where-Object { $_.FullName -eq 'dynamic/release/bin/prism.dll' }
    if (-not $entry) { throw "dynamic/release/bin/prism.dll is not in Prism $pinned's release" }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $out 'prism.dll'), $true)
} finally { $archive.Dispose() }
Write-Host "Prism $pinned"

Write-Host "staged into ${out}:"
Get-ChildItem $out -Filter *.dll | ForEach-Object { "  $($_.Name) $($_.Length) bytes" }
