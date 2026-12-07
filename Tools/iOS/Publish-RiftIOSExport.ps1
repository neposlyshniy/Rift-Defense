param(
    [string]$Repository = 'neposlyshniy/Rift-Defense',
    [switch]$AllowRemoteChanges,
    [switch]$FreeQuotaConfirmed
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$zipPath=Join-Path $projectRoot 'Builds\iOS\RiftDefense-Xcode.zip'
$workflowPath=Join-Path $projectRoot '.github\workflows\rift-ios-build.yml'
if(!(Test-Path -LiteralPath $zipPath)){throw 'Export/archive not found. Run Rift Defense > iOS > Export Xcode Project first.'}
$sha=(Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
if(!$AllowRemoteChanges -or !$FreeQuotaConfirmed){
    [pscustomobject]@{Archive=$zipPath;SHA256=$sha;RemoteChanges='None';Next='Explicit remote permission and confirmed free quota/zero spending budget are required.'}|ConvertTo-Json
    return
}
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Invalid repository name'}
# Use the existing Git Credential Manager account, never print its output/token.
$credentialInfo=[Diagnostics.ProcessStartInfo]::new('git','-c credential.interactive=false credential fill')
$credentialInfo.UseShellExecute=$false;$credentialInfo.CreateNoWindow=$true
$credentialInfo.RedirectStandardInput=$true;$credentialInfo.RedirectStandardOutput=$true;$credentialInfo.RedirectStandardError=$true
$credentialInfo.Environment['GIT_TERMINAL_PROMPT']='0';$credentialInfo.Environment['GCM_INTERACTIVE']='never'
$credentialProcess=[Diagnostics.Process]::Start($credentialInfo)
$credentialProcess.StandardInput.Write("protocol=https`nhost=github.com`n`n");$credentialProcess.StandardInput.Close()
$credentialOutput=$credentialProcess.StandardOutput.ReadToEnd();$credentialProcess.WaitForExit()
$tokenLine=($credentialOutput -split "`n"|Where-Object { $_.StartsWith('password=') }|Select-Object -First 1)
if($credentialProcess.ExitCode -ne 0 -or !$tokenLine){throw 'No existing noninteractive GitHub credential. Sign in with Git Credential Manager yourself; do not send a token in chat.'}
$token=$tokenLine.Substring(9).TrimEnd("`r")
$headers=@{Authorization="Bearer $token";Accept='application/vnd.github+json';'X-GitHub-Api-Version'='2022-11-28'}
function Request([string]$method,[string]$path,$body=$null){
    $args=@{Method=$method;Uri="https://api.github.com/$path";Headers=$headers}
    if($null -ne $body){$args.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 12 -Compress));$args.ContentType='application/json'}
    try { Invoke-RestMethod @args } catch { throw "GitHub $method $path failed; no credential details printed. Check repository permissions/Actions settings." }
}
$repo=Request GET "repos/$Repository"
if(!$repo.private -or !$repo.permissions.push){throw 'Only an existing private repository with write permission is allowed.'}
$remotePath="repos/$Repository/contents/.github/workflows/rift-ios-build.yml"
$existing=$null
try { $existing=Invoke-RestMethod -Uri "https://api.github.com/$remotePath" -Headers $headers }catch { if([int]$_.Exception.Response.StatusCode -ne 404){throw 'Cannot inspect workflow.'} }
$body=@{message='Add reviewed Rift Defense iOS Release build';content=[Convert]::ToBase64String([IO.File]::ReadAllBytes($workflowPath));branch=$repo.default_branch}
if($existing){$body.sha=$existing.sha}
$localText=[Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($workflowPath))
$remoteText=if($existing){[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($existing.content))}else{''}
if($localText -ne $remoteText){$null=Request PUT $remotePath $body}
$release=$null
try{$release=Invoke-RestMethod -Uri "https://api.github.com/repos/$Repository/releases/tags/ios-build-input" -Headers $headers}catch{if([int]$_.Exception.Response.StatusCode -ne 404){throw 'Cannot inspect private input release.'}}
if(!$release){$release=Request POST "repos/$Repository/releases" @{tag_name='ios-build-input';name='Private iOS build input';body='Approved Xcode export only. No Unity Library, account credentials or Apple ID.';prerelease=$true;target_commitish=$repo.default_branch}}
# Replace only our own named input. Never remove unrelated assets.
foreach($asset in $release.assets){if($asset.name -eq 'RiftDefense-Xcode.zip'){$null=Request DELETE "repos/$Repository/releases/assets/$($asset.id)"}}
try{$null=Invoke-RestMethod -Method Post -Uri "https://uploads.github.com/repos/$Repository/releases/$($release.id)/assets?name=RiftDefense-Xcode.zip" -Headers $headers -ContentType 'application/zip' -InFile $zipPath}catch{throw 'Private export upload failed; no secrets printed.'}
$requestId=[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')
$null=Request POST "repos/$Repository/actions/workflows/rift-ios-build.yml/dispatches" @{ref=$repo.default_branch;inputs=@{request_id=$requestId;sha256=$sha}}
$token=$credentialOutput=$tokenLine=$null
[pscustomobject]@{Repository=$Repository;Request=$requestId;SHA256=$sha;Actions="https://github.com/$Repository/actions/workflows/rift-ios-build.yml";ExpectedArtifact="RiftDefense-iOS-$requestId";Destination='Builds/iOS/RiftDefense.ipa'}|ConvertTo-Json
