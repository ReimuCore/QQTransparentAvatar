[CmdletBinding()]
param(
    [ValidateSet('Release','Debug')][string]$Configuration = 'Release',
    [string]$NuGetConfig,
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'This project requires Windows.' }
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$project = Join-Path $repo 'src\QQTransparentAvatar.csproj'
$artifacts = Join-Path $repo 'artifacts'
$app = Join-Path $artifacts 'app'
$stage = [IO.Path]::GetFullPath((Join-Path $artifacts 'package'))
$dist = Join-Path $repo 'dist'
if (-not $stage.StartsWith($artifacts + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe staging path.' }
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = $projectXml.GetElementsByTagName('Version')[0].InnerText

function Invoke-AppCheck([string[]]$Arguments) {
    $process = Start-Process -FilePath (Join-Path $app 'QQTransparentAvatar.exe') -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(60000)) { Stop-Process -Id $process.Id; throw 'App check timed out.' }
    if ($process.ExitCode -ne 0) { throw "App check failed: $($Arguments[0])" }
}

Push-Location $repo
try {
    $restore = @('restore', $project, '-p:NuGetAudit=false')
    if ($NuGetConfig) { $restore += @('--configfile', [IO.Path]::GetFullPath($NuGetConfig)) }
    & dotnet @restore
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed.' }
    & dotnet publish $project --no-restore -c $Configuration -o $app -p:NuGetAudit=false
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    if (-not $SkipTests) {
        & node --test (Join-Path $repo 'tests\backend.test.mjs')
        if ($LASTEXITCODE -ne 0) { throw 'Backend tests failed.' }
        $paintResult = Join-Path $artifacts 'paint-test.json'
        Invoke-AppCheck @('--paint-test', ('"' + $paintResult + '"'))
        $report = Get-Content -LiteralPath $paintResult -Raw | ConvertFrom-Json
        if (-not $report.passed) { throw 'Paint regression failed.' }
        Write-Output "Paint checks passed: $($report.checks)"
    }
    $screenshot = Join-Path $repo 'docs\screenshot.png'
    Invoke-AppCheck @('--render', ('"' + $screenshot + '"'))
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    New-Item -ItemType Directory -Path $stage,$dist -Force | Out-Null
    foreach ($name in @('QQTransparentAvatar.exe','QQTransparentAvatar.dll','QQTransparentAvatar.deps.json','QQTransparentAvatar.runtimeconfig.json','backend.mjs')) {
        Copy-Item -LiteralPath (Join-Path $app $name) -Destination (Join-Path $stage $name)
    }
    Copy-Item -LiteralPath (Join-Path $repo 'USAGE.txt') -Destination (Join-Path $stage 'README.txt')
    Copy-Item -LiteralPath (Join-Path $repo 'LICENSE') -Destination (Join-Path $stage 'LICENSE')
    $zip = Join-Path $dist "QQTransparentAvatar-v$version.zip"
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal -Force
    Write-Output "Built: $zip"
} finally { Pop-Location }
