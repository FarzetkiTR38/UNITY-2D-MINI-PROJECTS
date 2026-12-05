param(
    [string] $Subjects = 'Tools/ShapesExpansion/subjects.json',
    [string] $Work = 'Captures/Shapes1000/packed',
    [int] $Start = 51, [int] $End = 1000,
    [int] $Workers = 6, [int] $Attempts = 48,
    [string] $UnityData = 'C:/Program Files/Unity/Hub/Editor/6000.3.18f1/Editor/Data'
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Push-Location $repo
try {
    $mono = Join-Path $UnityData 'MonoBleedingEdge/bin/mono.exe'
    $compiler = Join-Path $UnityData 'MonoBleedingEdge/lib/mono/4.5/csc.exe'
    $extensions = Join-Path $UnityData 'MonoBleedingEdge/lib/mono/4.5/System.Web.Extensions.dll'
    $workDir = New-Item -ItemType Directory -Force -Path $Work
    $exe = Join-Path $workDir.FullName 'CampaignWriter.exe'
    $sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName)
    & $mono $compiler /nologo /optimize+ /langversion:latest /target:exe "/out:$exe" "/r:$extensions" $sources
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $mono $exe $Subjects $Work $Start $End $Workers $Attempts
    exit $LASTEXITCODE
} finally { Pop-Location }
