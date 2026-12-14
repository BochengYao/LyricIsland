[CmdletBinding()]
param(
    [Parameter(Mandatory, Position=0)]
    [ValidateSet('WebChecks','Web','Translation','Desktop','Fullscreen')]
    [string]$Scope,
    [switch]$NoRestore
)
$ErrorActionPreference = 'Stop'

function Invoke-ProjectCheck([string]$Program, [string[]]$Arguments) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "> $Program $Arguments"
    & $Program @Arguments
    $code = $LASTEXITCODE
    Write-Host "exit=$code elapsed=$($timer.ElapsedMilliseconds)ms"
    if ($code -ne 0) { throw "$Program $Arguments failed ($code)" }
}

$sdkPath = $env:TargetPlatformSdkPath
$sdkName = $env:TargetPlatformDisplayName
$skipFixture = $env:LYRICHOVER_SKIP_RELEASE_VERSION_FIXTURE
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    if ($Scope -in 'WebChecks','Web') {
        Set-Location website
        foreach ($script in 'test-esa-api','test-sol-web-fixes','check-support-security','test-esa-staging') {
            Invoke-ProjectCheck node @("scripts/$script.mjs")
        }
        Invoke-ProjectCheck node @('scripts/test-easter-song-contract.cjs')
        if ($Scope -eq 'Web') {
            Invoke-ProjectCheck node @('node_modules/typescript/bin/tsc','--noEmit')
            Invoke-ProjectCheck node @('scripts/build-esa-static.mjs')
        }
    } else {
        $restore = @()
        if ($NoRestore) { $restore += '--no-restore' }
        if ($Scope -eq 'Desktop') {
            # Only the nested candidate generator may skip its own transaction test.
            $env:LYRICHOVER_SKIP_RELEASE_VERSION_FIXTURE = $null
        }
        if ($Scope -ne 'Translation') {
            if (!$sdkPath) { $env:TargetPlatformSdkPath = 'C:\Program Files (x86)\Windows Kits\10\' }
            if (!$sdkName) { $env:TargetPlatformDisplayName = 'Windows' }
            Invoke-ProjectCheck dotnet (@('build','LyricHover.sln','-c','Release') + $restore)
            $run = @('run','--project','LyricHover.Tests','-c','Release','--no-build')
            if ($Scope -eq 'Fullscreen') { $run += @('--','--fullscreen-feature-fixture') }
            Invoke-ProjectCheck dotnet $run
        }
        if ($Scope -ne 'Fullscreen') {
            Invoke-ProjectCheck dotnet (@('run','--project','LyricHover.Core.TranslationContractTests','-c','Release') + $restore)
        }
    }
} finally {
    Pop-Location
    $env:TargetPlatformSdkPath = $sdkPath
    $env:TargetPlatformDisplayName = $sdkName
    $env:LYRICHOVER_SKIP_RELEASE_VERSION_FIXTURE = $skipFixture
}
