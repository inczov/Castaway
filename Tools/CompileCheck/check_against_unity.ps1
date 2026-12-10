# Compiles the whole Castaway project (runtime + editor) against the REAL
# Unity managed assemblies from an installed Unity Editor, instead of the
# hand-written stubs. Requires a Unity installation; no license is needed
# because this only uses the DLLs on disk.
#
# Usage: powershell -ExecutionPolicy Bypass -File Tools/CompileCheck/check_against_unity.ps1

param([string]$UnityEditorDir = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

function Find-UnityEditor {
    if ($UnityEditorDir) {
        if (Test-Path (Join-Path $UnityEditorDir 'Editor\Unity.exe')) { return (Resolve-Path $UnityEditorDir).Path }
        if (Test-Path (Join-Path $UnityEditorDir 'Unity.exe')) { return (Resolve-Path $UnityEditorDir).Path }
        throw "Unity.exe not found under $UnityEditorDir"
    }
    $candidates = @(
        (Join-Path $HOME 'Unity\*\Editor\Unity.exe'),
        'C:\Program Files\Unity\Hub\Editor\*\Editor\Unity.exe',
        'C:\Program Files\Unity*\Editor\Unity.exe'
    )
    foreach ($pattern in $candidates) {
        $found = Get-ChildItem $pattern -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | Select-Object -First 1
        if ($found) { return (Split-Path -Parent (Split-Path -Parent $found.FullName)) }
    }
    throw 'No Unity Editor installation found. Pass -UnityEditorDir.'
}

$editorDir = Find-UnityEditor
Write-Output "Using Unity at: $editorDir"
$managed = Join-Path $editorDir 'Editor\Data\Managed'

$dlls = New-Object System.Collections.Generic.List[string]
Get-ChildItem (Join-Path $managed 'UnityEngine') -Filter '*.dll' | ForEach-Object { $dlls.Add($_.FullName) }

# uGUI (UnityEngine.UI + EventSystems) ships as a package, not in Managed.
if (-not ($dlls | Where-Object { $_ -like '*UnityEngine.UI.dll' })) {
    $ugui = Get-ChildItem (Join-Path $editorDir 'Editor\Data') -Recurse -Filter 'UnityEngine.UI.dll' -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch 'PlaybackEngines' } |
        Sort-Object FullName | Select-Object -First 1
    if ($ugui) { $dlls.Add($ugui.FullName) }
    else { Write-Warning 'UnityEngine.UI.dll not found; UI scripts may fail to compile.' }
}

$checkDir = Join-Path $PSScriptRoot 'RealUnityCheck'
New-Item -ItemType Directory -Force -Path $checkDir | Out-Null
$csprojPath = Join-Path $checkDir 'RealUnityCheck.csproj'

$references = $dlls | ForEach-Object {
    $name = [System.IO.Path]::GetFileNameWithoutExtension($_)
    "    <Reference Include=`"$name`"><HintPath>$($_)</HintPath><Private>false</Private></Reference>"
}

$csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>disable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <NoWarn>CS0067;CS0169;CS0649</NoWarn>
    <DefineConstants>UNITY_EDITOR;UNITY_2022_3_OR_NEWER;UNITY_6000_0_OR_NEWER;ENABLE_LEGACY_INPUT_MANAGER</DefineConstants>
    <UnityInstall>$editorDir</UnityInstall>
  </PropertyGroup>
  <ItemGroup>
$($references -join "`n")
  </ItemGroup>
  <ItemGroup>
    <Compile Include="$root\Assets\Scripts\**\*.cs" />
    <Compile Include="$root\Assets\Editor\**\*.cs" />
  </ItemGroup>
</Project>
"@
Set-Content -Path $csprojPath -Value $csproj -Encoding UTF8

Push-Location $checkDir
try {
    dotnet build RealUnityCheck.csproj -v q
    $exit = $LASTEXITCODE
}
finally {
    Pop-Location
}
exit $exit
