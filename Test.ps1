param([string]$Game = "$PSScriptRoot\..\Am I Nima")
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $managed = Join-Path $Game 'Am I Nima_Data\Managed'
    $py = if (Test-Path 'work\env\Scripts\python.exe') { 'work\env\Scripts\python.exe' } else { 'python.exe' }
    & $py -X utf8 src\test.py
    if ($LASTEXITCODE) {throw 'Failed to prepare tests'}
    Copy-Item (Join-Path $managed 'Ink-Libraries.dll') work\Ink-Libraries.dll -Force
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /codepage:65001 /out:work\VerifyRU.exe /r:work\NimaRU.dll /r:work\Ink-Libraries.dll "/r:$managed\netstandard.dll" src\Test.cs
    if ($LASTEXITCODE) {throw 'Test compilation failed'}
    '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' | Set-Content work/VerifyRU.runtimeconfig.json -Encoding Ascii
    & dotnet .\work\VerifyRU.exe work\story.json work\test-story.json work\tables.test
    if ($LASTEXITCODE) {throw 'Tests failed'}
} finally {Pop-Location}
