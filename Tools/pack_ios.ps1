# Packs Builds\iOS into Builds\ios-export.zip for the cloud Mac. Run Tools\unity.ps1 -Step iOS first.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$export = "$root\Builds\iOS"; $zip = "$root\Builds\ios-export.zip"
if (-not (Test-Path "$export\Unity-iPhone.xcodeproj\project.pbxproj")) { throw "No export in $export. Run Tools\unity.ps1 -Step iOS first." }
$signing = Get-ChildItem $export -Recurse -File | Where-Object { $_.Extension -in '.p12','.p8','.cer','.mobileprovision' }
if ($signing) { throw "Signing files must not be packed: $($signing.FullName -join ', ')" }
if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
  # DoNotShip holds debug data with local folder paths.
  Get-ChildItem $export -Recurse -File | Where-Object { $_.FullName -notmatch '_DoNotShip\\' } | ForEach-Object {
    # A Mac needs forward slashes; Compress-Archive in Windows PowerShell writes backslashes.
    $name = $_.FullName.Substring($export.Length + 1).Replace('\', '/')
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $name, 'Optimal')
  }
  "Packed $((Get-ChildItem $export -Recurse -File | Where-Object { $_.FullName -notmatch '_DoNotShip\\' }).Count) files"
} finally { $archive.Dispose() }
$size = (Get-Item $zip).Length
"{0}  {1:N0} MB" -f $zip, ($size / 1MB)
if ($size -ge 2GB) { throw 'GitHub refuses release files of 2 GB or more.' }
