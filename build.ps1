[CmdletBinding()]
param(
    [ValidateSet("Windows", "Android")]
    [string]$Platform
)

if ([string]::IsNullOrWhiteSpace($Platform)) {
    Write-Host "Select the target build platform:"
    Write-Host "  1. Windows"
    Write-Host "  2. Android"

    switch (Read-Host "Enter 1 or 2") {
        "1" { $Platform = "Windows" }
        "2" { $Platform = "Android" }
        default { throw "Choose 1 for Windows or 2 for Android." }
    }
}

$project = Join-Path $PSScriptRoot "TranslateUs.sln"
dotnet build $project --configuration Release "-p:Platform=$Platform"
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$buildRoot = Join-Path (Split-Path $PSScriptRoot -Parent) "TranslateUsBuild/$Platform/bin"
$outputDirectory = Join-Path $buildRoot "TranslateUs/Release/net6.0"
$translateUs = Join-Path $outputDirectory "TranslateUs.dll"
if (-not (Test-Path $translateUs)) {
    throw "Build succeeded but the plugin was not found: $translateUs"
}

Write-Host "TranslateUs plugin: $translateUs"
if ($Platform -eq "Windows") {
    $loader = Join-Path $outputDirectory "ULMLoader.dll"
    if (-not (Test-Path $loader)) {
        throw "Windows build succeeded but ULMLoader was not found: $loader"
    }
    Write-Host "ULMLoader plugin: $loader"
}
