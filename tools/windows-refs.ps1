# Copy the Windows build's reference assemblies from the game into refs/windows/ (gitignored), so
# the Windows projects (windows/host, windows/module) compile on this machine and on the Mac.
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/windows-refs.ps1 ["C:\path\to\9 Kings"]
# Run it on Windows after BepInEx has started the game once (that start generates BepInEx/interop),
# and again after a game update or a BepInEx update. refs/windows/version.txt records what it copied.
# These are game and loader assemblies: never commit them.
param([string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\9 Kings')
$ErrorActionPreference = 'Stop'

$repo = Split-Path -Parent $PSScriptRoot
$bepinex = Join-Path $GameDir 'BepInEx'
$interop = Join-Path $bepinex 'interop'
if (-not (Test-Path (Join-Path $interop 'Assembly-CSharp.dll'))) {
    throw "No interop assemblies in $interop. Install BepInEx 6 (tools/install-steam.ps1) and start the game once first."
}

$dest = Join-Path $repo 'refs\windows'
if (Test-Path $dest) { Remove-Item -Recurse -Force $dest }
New-Item -ItemType Directory -Force (Join-Path $dest 'interop'), (Join-Path $dest 'core') | Out-Null

# The game, Unity and Il2Cpp corlib, as Il2CppInterop generated them.
Copy-Item (Join-Path $interop '*.dll') (Join-Path $dest 'interop')

# The loader: BepInEx, Il2CppInterop, Harmony.
foreach ($name in 'BepInEx.Core', 'BepInEx.Unity.IL2CPP', 'BepInEx.Unity.Common', 'Il2CppInterop.Runtime',
                  'Il2CppInterop.Common', 'Il2CppInterop.HarmonySupport', '0Harmony') {
    Copy-Item (Join-Path $bepinex "core\$name.dll") (Join-Path $dest 'core')
}

$hash = Get-Content (Join-Path $interop 'assembly-hash.txt') -ErrorAction SilentlyContinue
# Steam's build id, from the library's app manifest beside steamapps/common.
$manifest = Join-Path (Split-Path -Parent (Split-Path -Parent $GameDir)) 'appmanifest_2784470.acf'
$build = Select-String -Path $manifest -Pattern '"buildid"\s+"(\d+)"' -ErrorAction SilentlyContinue |
    Select-Object -First 1 | ForEach-Object { $_.Matches[0].Groups[1].Value }
@(
    "copied: $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    "from: $GameDir"
    "steam build: $build"
    "interop hash: $hash"
) | Set-Content (Join-Path $dest 'version.txt')

$count = (Get-ChildItem -Recurse -File $dest).Count
Write-Host "Copied $count files to $dest"
