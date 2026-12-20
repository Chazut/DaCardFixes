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

Build-AddonProject 'DaCardFixes.csproj'
Build-AddonProject 'server\DaCardFixes.Server.csproj'
$dll = Join-Path $PSScriptRoot 'bin\Release\net472\DaCardFixes.dll'
$serverDll = Join-Path $PSScriptRoot 'server\bin\Release\net10.0\DaCardFixes.Server.dll'
if ($Test) {
    Build-AddonProject 'tests\Checks.csproj'
    $checks = Join-Path $PSScriptRoot 'tests\bin\Release\net472\Checks.exe'
    & $checks $SptRoot
    if ($LASTEXITCODE -ne 0) { throw 'Renderer lifecycle checks failed.' }
    & $checks $SptRoot (Resolve-Path -LiteralPath $DaCardDll).Path $dll
    if ($LASTEXITCODE -ne 0) { throw 'DaCard client compatibility checks failed.' }
    Build-AddonProject 'server-tests\ServerChecks.csproj'
    $serverChecks = Join-Path $PSScriptRoot 'server-tests\bin\Release\net10.0\ServerChecks.dll'
    & dotnet $serverChecks "$SptRoot\SPT_Runtime" $serverDll
    if ($LASTEXITCODE -ne 0) { throw 'DaCard server compatibility checks failed.' }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$version = [System.Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
if ([System.Reflection.AssemblyName]::GetAssemblyName($serverDll).Version.ToString(3) -ne $version) {
    throw 'Client and server addon versions must match.'
}
$artifacts = Join-Path $PSScriptRoot 'artifacts'
$null = New-Item -ItemType Directory -Force -Path $artifacts
$zip = Join-Path $artifacts "DaCardFixes-$version.zip"
$entry = 'BepInEx/plugins/DaCardFixes/DaCardFixes.dll'
$serverEntry = 'SPT_Runtime/user/mods/DaCardFixes/DaCardFixes.Server.dll'
$license = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'LICENSE')).Path
$stream = [System.IO.File]::Create($zip)
try {
    $archive = [System.IO.Compression.ZipArchive]::new($stream, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $dll, $entry)
        $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $serverDll, $serverEntry)
        # Either component can be installed on a separate machine.
        foreach ($component in @($entry, $serverEntry)) {
            $notice = $component.Substring(0, $component.LastIndexOf('/') + 1) + 'LICENSE.txt'
            $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $license, $notice)
        }
    }
    finally { $archive.Dispose() }
}
finally { $stream.Dispose() }
Write-Output "Created $zip"
