param([string]$Game = "$PSScriptRoot\..\..\Am I Nima")
$ErrorActionPreference = 'Stop'
if (Get-Process 'Am I Nima' -ErrorAction SilentlyContinue) {throw 'Close the game before testing'}
$project = (Resolve-Path -LiteralPath "$PSScriptRoot\..").Path
$source = (Resolve-Path -LiteralPath $Game).Path
$installer = (Resolve-Path -LiteralPath "$project\release\AmINima-RU.exe").Path
# A fresh directory keeps the test bootstrap separate from the Steam installation.
$root = Join-Path $project ('work\layout-' + [Guid]::NewGuid().ToString('N'))
$aa = 'Am I Nima_Data\StreamingAssets\aa\StandaloneWindows64'
$data = "$root\Am I Nima_Data"
$managed = "$data\Managed"
New-Item -ItemType Directory -Path "$root\$aa" | Out-Null
$files = @('Am I Nima.exe','UnityPlayer.dll','MonoBleedingEdge','Am I Nima_Data\data.unity3d',
    'Am I Nima_Data\Managed','Am I Nima_Data\Resources','Am I Nima_Data\resources.resource',
    'Am I Nima_Data\boot.config','Am I Nima_Data\app.info',
    "$aa\localization-string-tables-english(en)_assets_all.bundle")
if (Test-Path -LiteralPath "$source\Am I Nima_Data\NimaRU.Backup") {$files += 'Am I Nima_Data\NimaRU.Backup'}
foreach ($file in $files) {
    Copy-Item -LiteralPath "$source\$file" -Destination "$root\$file" -Recurse
}
$run = Start-Process -FilePath $installer -WindowStyle Hidden -Wait -PassThru -ArgumentList "--install ""$root""" -RedirectStandardError "$root\install-errors.log"
if ($run.ExitCode) {throw "Test installation failed. See $root\install-errors.log"}

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$references = @('mscorlib','System','System.Core','netstandard','UnityEngine.CoreModule',
    'UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.UIModule',
    'UnityEngine.TextCoreFontEngineModule','Unity.TextMeshPro','NimaRU') | ForEach-Object { "/r:$managed\$_.dll" }
& $csc /nologo /noconfig /nostdlib /codepage:65001 /optimize+ /target:library "/out:$managed\LayoutQA.dll" @references "$PSScriptRoot\LayoutQA.cs"
if ($LASTEXITCODE) {throw 'Layout test compilation failed'}
$scripts = Get-Content -Raw -LiteralPath "$source\Am I Nima_Data\ScriptingAssemblies.json" | ConvertFrom-Json
$scripts.names += @("NimaRU.dll","LayoutQA.dll")
$scripts.types += @(16,16)
$scripts | ConvertTo-Json -Compress | Set-Content -Encoding Ascii -LiteralPath "$data\ScriptingAssemblies.json"
'{"root":[{"assemblyName":"LayoutQA","nameSpace":"","className":"LayoutQA","methodName":"Run","loadTypes":3,"isUnityClass":false}]}' | Set-Content -Encoding Ascii -LiteralPath "$data\RuntimeInitializeOnLoads.json"

$unity = Start-Process -FilePath "$root\Am I Nima.exe" -WorkingDirectory $root -WindowStyle Hidden -ArgumentList '-batchmode -nographics -noaudio -logFile "qa-unity.log"' -PassThru
if (!$unity.WaitForExit(60000)) {
    if ($unity.Path -eq "$root\Am I Nima.exe") { $unity.Kill(); $unity.WaitForExit() }
    throw "Timeout. See $root\qa-unity.log"
}
$lines = Get-Content -Encoding UTF8 -LiteralPath "$root\LayoutQA.log"
$lines
if ($unity.ExitCode -or $lines[-1] -ne 'OK') {throw "Layout test failed. See $root\LayoutQA.log"}
