# Builds the Rust mesh generator and regenerates Assets/Models.
#
# This machine has no MSVC linker. The script therefore uses the
# windows-gnu Rust toolchain together with the rust-lld linker that ships
# with Rust, plus a tiny dlltool shim (Tools/DllToolShim) that translates
# rustc's raw-dylib import generation into an lld-link call.
#
# Usage:  powershell -ExecutionPolicy Bypass -File Tools/build_models.ps1

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$toolchain = 'stable-x86_64-pc-windows-gnu'

$lldBin = Join-Path $HOME ".rustup\toolchains\$toolchain\lib\rustlib\x86_64-pc-windows-gnu\bin"
if (-not (Test-Path $lldBin)) {
    throw "Rust toolchain '$toolchain' not found. Install it with: rustup toolchain install $toolchain"
}

$shimProject = Join-Path $root 'Tools/DllToolShim/DllToolShim.csproj'
$shimOut = Join-Path $root 'Tools/DllToolShim/bin/Release/net8.0'
dotnet build $shimProject -c Release | Out-Null
Copy-Item (Join-Path $shimOut 'DllToolShim.exe') (Join-Path $shimOut 'dlltool.exe') -Force

$env:PATH = "$shimOut;$lldBin;$lldBin\gcc-ld;$env:PATH"
$env:RUSTFLAGS = '-C linker=rust-lld -C link-self-contained=yes'

Push-Location (Join-Path $root 'Tools/RustMeshGen')
try {
    cargo "+$toolchain" build --release
    & '.\target\release\castaway-meshgen.exe'
}
finally {
    Pop-Location
}
