[CmdletBinding()]
param(
    [string] $SptRoot = 'C:\Games\SPT-4.1',
    [string] $DaCardDll,
    [switch] $Test
)

$ErrorActionPreference = 'Stop'
$SptRoot = (Resolve-Path -LiteralPath $SptRoot).Path
if (!$DaCardDll) { $DaCardDll = Join-Path $SptRoot 'BepInEx\plugins\DaCard\DaCard.Client.dll' }

function Build-AddonProject([string] $Project) {
    dotnet build (Join-Path $PSScriptRoot $Project) -c Release --nologo "-p:SptRoot=$SptRoot"
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $Project." }
}

Build-AddonProject 'DaCardStutterFix.csproj'
$dll = Join-Path $PSScriptRoot 'bin\Release\net472\DaCardStutterFix.dll'
if ($Test) {
    Build-AddonProject 'tests\Checks.csproj'
    $checks = Join-Path $PSScriptRoot 'tests\bin\Release\net472\Checks.exe'
    & $checks $SptRoot
    if ($LASTEXITCODE -ne 0) { throw 'Renderer lifecycle checks failed.' }
    & $checks $SptRoot (Resolve-Path -LiteralPath $DaCardDll).Path $dll
    if ($LASTEXITCODE -ne 0) { throw 'DaCard client compatibility checks failed.' }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$version = [System.Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$null = New-Item -ItemType Directory -Force -Path $artifacts
$zip = Join-Path $artifacts "DaCard-Stutter-Fix-$version.zip"
$entry = 'BepInEx/plugins/DaCardStutterFix/DaCardStutterFix.dll'
$stream = [System.IO.File]::Create($zip)
try {
    $archive = [System.IO.Compression.ZipArchive]::new($stream, [System.IO.Compression.ZipArchiveMode]::Create)
    try { $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $dll, $entry) }
    finally { $archive.Dispose() }
}
finally { $stream.Dispose() }
Write-Output "Created $zip"
