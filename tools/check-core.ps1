param(
    [string]$UnityRoot = 'C:\UnityEditors\6000.3.25f1\Editor\Data',
    [string[]]$Suite = @('JsonTests','CoreTests','CampaignIntegrationTests','StoryDecisionTests','TimeCycleTests','FuelTransferTests','MedicineCabinetTests','MainlineAuthoredAwaySaveTests','ConversationTests','RadioAccumulationTests','StoryProgressionTests','NightPreparationTests')
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$mono = Join-Path $UnityRoot 'MonoBleedingEdge/bin/mono.exe'
$compiler = Join-Path $UnityRoot 'MonoBleedingEdge/lib/mono/msbuild/Current/bin/Roslyn/csc.exe'
foreach ($dependency in @($mono,$compiler)) {
    if (-not (Test-Path -LiteralPath $dependency -PathType Leaf)) { throw 'Unity Mono/Roslyn not found. Specify -UnityRoot pointing to Editor/Data.' }
}
$scratch = Join-Path $projectRoot ('work/core-tests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$previousTemp = $env:TEMP
$previousTmp = $env:TMP
$env:TEMP = $scratch
$env:TMP = $scratch
try {
    if ($Suite.Count -eq 1 -and $Suite[0] -eq 'all') {
        $Suite = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'tests') -Filter '*Tests.cs' -File | Sort-Object Name | ForEach-Object BaseName)
    }
    Push-Location -LiteralPath $projectRoot
    try {
        foreach ($name in $Suite) {
            if ($name -notmatch '^[A-Za-z0-9_]+Tests$') { throw "Invalid suite name: $name" }
            $testFile = Join-Path $projectRoot "tests/$name.cs"
            if (-not (Test-Path -LiteralPath $testFile -PathType Leaf)) { throw "Unknown test suite: $name" }
            $sources = @(Get-ChildItem -LiteralPath 'Assets/Scripts/Shared' -Filter '*.cs' -File | ForEach-Object FullName)
            if ($name -ne 'JsonTests') {
                $sources += @(Get-ChildItem -LiteralPath 'Assets/Scripts/Core' -Filter '*.cs' -File | ForEach-Object FullName)
                $sources += @(Get-ChildItem -LiteralPath 'tests/TestSupport' -Filter '*.cs' -File | ForEach-Object FullName)
            }
            $executable = Join-Path $scratch "$name.exe"
            & $mono $compiler /nologo /langversion:latest "/out:$executable" "/main:$name" $sources $testFile
            if ($LASTEXITCODE -ne 0) { throw "Compile failed: $name" }
            & $mono $executable
            if ($LASTEXITCODE -ne 0) { throw "Tests failed: $name" }
        }
        Write-Output "CORE_CHECKS_OK: $($Suite.Count) suites; no Unity Player or private media required."
    } finally { Pop-Location }
} finally {
    $env:TEMP = $previousTemp
    $env:TMP = $previousTmp
}
