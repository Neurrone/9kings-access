# Install the mod into Steam's copy of 9 Kings on Windows, so launching from Steam loads it.
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/install-steam.ps1 [--debug] [--module-only] ["C:\path\to\9 Kings"]
# The Windows counterpart of tools/install-steam.sh. The game folder defaults to where Steam has
# 9 Kings installed. It copies the loader (vendor/bepinex, BepInEx 6 for IL2CPP with its own .NET
# runtime) and the mod. Running it again updates the loader and the mod; BepInEx/config is kept,
# and so are BepInEx/interop and BepInEx/unity-libs, which BepInEx regenerates itself when the game
# changes. Steam needs no launch option: the loader's winhttp.dll starts BepInEx with the game.
#
# Default: the Release build (tools/windows-build.ps1 -Release), no dev server.
# --debug: the Debug build (tools/windows-build.ps1) with the dev server on and speech NOT muted, for
#   testing while the owner plays. --module-only copies only the module and assets and is safe while
#   the game runs; then POST /reload swaps it in.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

$config = 'Release'
$moduleOnly = $false
$gameDir = $null
foreach ($arg in $args) {
    switch -regex ($arg) {
        '^--debug$' { $config = 'Debug'; continue }
        '^--module-only$' { $moduleOnly = $true; continue }
        '^-' { throw "unknown option $arg" }
        default { $gameDir = $arg }
    }
}

if (-not $gameDir) {
    # Steam's libraries, from its library list; 9 Kings is Steam app 2784470.
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { throw "Steam was not found; pass the game folder" }
    $libraries = @($steam) + (Select-String -Path (Join-Path $steam 'steamapps\libraryfolders.vdf') -Pattern '"path"\s+"([^"]+)"' |
        ForEach-Object { $_.Matches[0].Groups[1].Value -replace '\\\\', '\' })
    foreach ($library in $libraries) {
        if (Test-Path (Join-Path $library 'steamapps\appmanifest_2784470.acf')) {
            $gameDir = Join-Path $library 'steamapps\common\9 Kings'
            break
        }
    }
}
if (-not $gameDir -or -not (Test-Path (Join-Path $gameDir '9Kings.exe'))) { throw "9 Kings was not found at: $gameDir" }
$gameDir = (Resolve-Path $gameDir).Path

$stage = Join-Path $repo "build\windows\$config"
if (-not (Test-Path (Join-Path $stage 'NineKingsAccess.dll')) -or -not (Test-Path (Join-Path $stage 'module\NineKingsAccess.Module.dll'))) {
    $build = if ($config -eq 'Release') { 'tools/windows-build.ps1 -Release' } else { 'tools/windows-build.ps1' }
    throw "no $config build in ${stage}: run $build first"
}

$plugin = Join-Path $gameDir 'BepInEx\plugins\NineKingsAccess'

function Copy-Assets {
    # A mirror, so a string table deleted from the repo goes from the game too.
    robocopy (Join-Path $repo 'assets') (Join-Path $plugin 'assets') /MIR /NJH /NJS /NFL /NDL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "copying the assets failed (robocopy $LASTEXITCODE)" }
    $global:LASTEXITCODE = 0
}

if ($moduleOnly) {
    if (-not (Test-Path (Join-Path $plugin 'NineKingsAccess.dll'))) { throw "the mod is not installed: run a full install first" }
    # The module must match the installed host: a Debug module calls dev-server code a Release host
    # doesn't have, and speech breaks. The dev-server marker says which build is installed.
    $installed = if (Test-Path (Join-Path $plugin 'dev-server')) { 'Debug' } else { 'Release' }
    if ($installed -ne $config) { throw "a $installed build is installed; install the $config build in full first" }
    Copy-Item (Join-Path $stage 'module\NineKingsAccess.Module.dll') (Join-Path $plugin 'module') -Force
    Copy-Assets
    Write-Host "installed the $config module and assets into $plugin"
    exit 0
}

$running = Get-Process 9Kings -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($gameDir, [StringComparison]::OrdinalIgnoreCase) }
if ($running) { throw "the game is running: quit it first, or use --module-only" }

$zip = Join-Path $repo 'vendor\bepinex\BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793.zip'
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("ninekings-bepinex-" + [Guid]::NewGuid().ToString('N'))
try {
    Expand-Archive -Path $zip -DestinationPath $tmp

    # The loader and the mod are replaced whole so nothing of an older version lingers.
    foreach ($old in (Join-Path $gameDir 'BepInEx\core'), (Join-Path $gameDir 'dotnet'), $plugin) {
        if (Test-Path $old) { Remove-Item -Recurse -Force $old }
    }
    New-Item -ItemType Directory -Force (Join-Path $gameDir 'BepInEx') | Out-Null
    Copy-Item (Join-Path $tmp 'BepInEx\core') (Join-Path $gameDir 'BepInEx\core') -Recurse
    Copy-Item (Join-Path $tmp 'dotnet') (Join-Path $gameDir 'dotnet') -Recurse
    foreach ($file in 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version') {
        Copy-Item (Join-Path $tmp $file) $gameDir -Force
    }
} finally {
    if (Test-Path $tmp) { Remove-Item -Recurse -Force $tmp }
}

New-Item -ItemType Directory -Force (Join-Path $plugin 'module'), (Join-Path $plugin 'Native') | Out-Null
Copy-Item (Join-Path $stage 'NineKingsAccess.dll') $plugin
Copy-Item (Join-Path $stage 'module\NineKingsAccess.Module.dll') (Join-Path $plugin 'module')
Copy-Item (Join-Path $repo 'vendor\windows\loadstar.dll'), (Join-Path $repo 'vendor\windows\prism.dll') (Join-Path $plugin 'Native')
Copy-Assets
# The dev server only in a Debug install, with Roslyn for /eval. Never the mute marker: the owner
# plays with speech.
if ($config -eq 'Debug') {
    Copy-Item (Join-Path $stage 'dev') (Join-Path $plugin 'dev') -Recurse
    New-Item -ItemType File (Join-Path $plugin 'dev-server') | Out-Null
}

Write-Host "Installed $config into $gameDir"
Write-Host "Start the game from Steam as usual; no launch option is needed."
