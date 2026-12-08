param([string]$AssetName)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$iosRoot=Join-Path $projectRoot 'Builds\iOS'
$source=Join-Path $iosRoot 'Xcode'
$report=Get-Content -LiteralPath (Join-Path $iosRoot 'export-result.json') -Raw|ConvertFrom-Json
if($report.result -ne 'Succeeded' -or !(Test-Path -LiteralPath (Join-Path $source 'Unity-iPhone.xcodeproj'))){throw 'Successful Xcode export required'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
if(!$AssetName){$AssetName="RiftDefense-Xcode-$($report.version)-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')).zip"}
if($AssetName -notmatch '^RiftDefense-Xcode[-_A-Za-z0-9.]*\.zip$'){throw 'Invalid export asset name'}
$destination=Join-Path $iosRoot $AssetName
$stream=[IO.File]::Open($destination,[IO.FileMode]::Create)
$zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
try{
 foreach($file in Get-ChildItem -LiteralPath $source -File -Recurse){
  $relative=$file.FullName.Substring($source.Length+1).Replace('\','/')
  $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$relative,[IO.Compression.CompressionLevel]::Optimal)
 }
 foreach($dir in Get-ChildItem -LiteralPath $source -Directory -Recurse){
  if(!(Get-ChildItem -LiteralPath $dir.FullName -Force|Select-Object -First 1)){$null=$zip.CreateEntry($dir.FullName.Substring($source.Length+1).Replace('\','/')+'/')}
 }
}finally{$zip.Dispose();$stream.Dispose()}
$hash=(Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
$result=[pscustomobject]@{Archive=$destination;Bytes=(Get-Item -LiteralPath $destination).Length;SHA256=$hash;IsIPA=$false;Status='Xcode export ready; native macOS compilation pending'}
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $iosRoot 'archive-result.json') -Encoding utf8
$result|ConvertTo-Json
