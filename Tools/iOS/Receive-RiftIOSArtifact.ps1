param([Parameter(Mandatory=$true)][string]$ArtifactZip)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outputDirectory=Join-Path $projectRoot 'Builds\iOS'
$ipaPath=Join-Path $outputDirectory 'RiftDefense.ipa'
$pendingPath=Join-Path $outputDirectory '.RiftDefense.ipa.pending'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$artifact=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $ArtifactZip))
try{
 $ipaEntry=$artifact.GetEntry('RiftDefense.ipa');$digestEntry=$artifact.GetEntry('RiftDefense.ipa.sha256')
 if($null -eq $ipaEntry -or $null -eq $digestEntry){throw 'Expected compiled IPA and checksum in workflow artifact'}
 if($ipaEntry.Length -gt 2GB){throw 'Unexpected IPA size'}
 $reader=[IO.StreamReader]::new($digestEntry.Open())
 try{$digest=$reader.ReadToEnd()}finally{$reader.Dispose()}
 if($digest -notmatch '^([a-fA-F0-9]{64})\s+RiftDefense\.ipa'){throw 'Invalid workflow SHA256 file'}
 $expected=$Matches[1]
 [IO.Compression.ZipFileExtensions]::ExtractToFile($ipaEntry,$pendingPath,$true)
 $actual=(Get-FileHash -LiteralPath $pendingPath -Algorithm SHA256).Hash
 if($actual -ne $expected){throw 'IPA checksum does not match verified cloud artifact'}
 $log=$artifact.GetEntry('xcodebuild.log')
 if($null -ne $log){[IO.Compression.ZipFileExtensions]::ExtractToFile($log,(Join-Path $outputDirectory 'xcodebuild.log'),$true)}
}finally{$artifact.Dispose()}
$ipa=[IO.Compression.ZipFile]::OpenRead($pendingPath)
try{
 $info=@($ipa.Entries | Where-Object {$_.FullName -match '^Payload/[^/]+\.app/Info\.plist$'})
 if($info.Count -ne 1){throw 'Expected exactly one app in IPA Payload'}
 $appPath=$info[0].FullName.Substring(0,$info[0].FullName.Length-'Info.plist'.Length)
 $main=@($ipa.Entries|Where-Object {$_.FullName.StartsWith($appPath) -and $_.FullName.Substring($appPath.Length) -notmatch '/' -and $_.Length -gt 0})
 $foundMachO=$false
 foreach($entry in $main){
  if($entry.Length -lt 8){continue};$binary=[IO.BinaryReader]::new($entry.Open())
  try{if($binary.ReadUInt32() -eq 4277009103 -and $binary.ReadUInt32() -eq 16777228){$foundMachO=$true}}finally{$binary.Dispose()}
 }
 if(!$foundMachO){throw 'No compiled ARM64 Mach-O main executable found'}
 if(!@($ipa.Entries|Where-Object{$_.FullName.EndsWith('/UnityFramework.framework/UnityFramework')}).Count){throw 'Missing UnityFramework executable'}
 $notices=@($ipa.Entries|Where-Object{$_.FullName.EndsWith('/ThirdPartyNotices.txt')})
 $result=[pscustomobject]@{IPA=$ipaPath;Bytes=(Get-Item -LiteralPath $pendingPath).Length;SHA256=$actual;CloudChecksumMatched=$true;CompiledARM64MachO=$true;UnityFramework=$true;ThirdPartyNoticesPresent=$notices.Count -gt 0;Signing='Unsigned; sign/install with Sideloadly yourself'}
}finally{$ipa.Dispose()}
# Preserve the last working IPA until both checksum and executable validation pass.
Copy-Item -LiteralPath $pendingPath -Destination $ipaPath -Force
Remove-Item -LiteralPath $pendingPath
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $outputDirectory 'ipa-verification.json') -Encoding utf8
$result|ConvertTo-Json
