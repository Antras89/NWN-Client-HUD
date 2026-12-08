$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $repo 'dist/hud'
dotnet publish (Join-Path $repo 'hud/NWN.ClientHUD.csproj') -c Release -o $publish -p:RunPostBuildEvent=Never --nologo -v:quiet
if ($LASTEXITCODE -ne 0) { throw 'HUD build failed' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$package = Join-Path $repo 'NWN-HUD-Defensive-installer.zip'
$zip = [IO.Compression.ZipFile]::Open($package, 'Update')
try {
    $files = @('NWN.ClientHUD.exe','NWN.ClientHUD.dll','NWN.ClientHUD.deps.json','NWN.ClientHUD.runtimeconfig.json','NWN.ClientHUD.pdb')
    foreach ($name in $files) {
        $entry = $zip.GetEntry($name)
        if ($entry) { $entry.Delete() }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $publish $name), $name) | Out-Null
    }
    foreach ($file in Get-ChildItem (Join-Path $repo 'hud') -File) {
        $relative = 'source/ClientHud/' + $file.Name
        $entry = $zip.GetEntry($relative)
        if ($entry) { $entry.Delete() }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $relative) | Out-Null
    }
} finally { $zip.Dispose() }
