# Build from the Windows VM.
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/windows-build.ps1 [-Release] [-Mac]
# Builds the Windows target (windows/host, windows/module) and stages it in build/windows/<Configuration>/.
# -Mac also builds the Mac target and runs the unit tests, against the Mac test rig through the shared
#   home folder (\\Mac\Home\9kings-rig.noindex). Its output and restore state go to obj\win and bin\win
#   and its staging to a temporary folder, so the Mac's own build state and build/<Configuration>/ are
#   left alone. Run it before committing from the VM: it is the Mac's dotnet build and dotnet test.
param([switch]$Release, [switch]$Mac)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$config = if ($Release) { 'Release' } else { 'Debug' }

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed" }
}

# The module's project reference builds the host too.
Invoke-Dotnet build (Join-Path $repo 'windows\module\NineKingsAccess.Module.Windows.csproj') -c $config -nologo -v q

if ($Mac) {
    $rig = '\\Mac\Home\9kings-rig.noindex'
    if (-not (Test-Path "$rig\game\BepInEx\core\BepInEx.dll")) { throw "the Mac test rig is not reachable at $rig" }
    $stage = Join-Path ([IO.Path]::GetTempPath()) "NineKingsAccess-mac-check\$config\"
    # Environment, not -p: these must stay overridable per project, and must not reach the
    # Windows projects as global properties. The Mac's own obj and bin are kept out of the globs.
    $env:BaseIntermediateOutputPath = 'obj\win\'
    $env:BaseOutputPath = 'bin\win\'
    $env:DefaultItemExcludes = 'obj/**;bin/**'
    try {
        foreach ($p in 'module\NineKingsAccess.Module.csproj', 'tests\NineKingsAccess.Tests.csproj') {
            Invoke-Dotnet build (Join-Path $repo $p) -c $config -nologo -v q "-p:RigDir=$rig" "-p:StageDir=$stage"
        }
        Invoke-Dotnet test (Join-Path $repo 'tests\NineKingsAccess.Tests.csproj') -c $config --no-build -nologo -v q
    } finally {
        Remove-Item Env:BaseIntermediateOutputPath, Env:BaseOutputPath, Env:DefaultItemExcludes -ErrorAction SilentlyContinue
    }
}
Write-Host "Built $config into $(Join-Path $repo "build\windows\$config")$(if ($Mac) { ', and checked the Mac build and tests' })"
