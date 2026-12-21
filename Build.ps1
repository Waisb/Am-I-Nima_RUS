param([string]$Game = "$PSScriptRoot\..\Am I Nima", [switch]$Preview, [switch]$InstallerOnly)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $out = if ($Preview) { 'work\preview' } else { 'release' }
    New-Item -ItemType Directory -Force $out | Out-Null
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if ($InstallerOnly) {
        # Keep the existing translation and its installed SHA-256 checksum intact.
        $previous = [IO.File]::ReadAllBytes("$PSScriptRoot\release\AmINima-RU.exe")
        $stream = [Reflection.Assembly]::Load($previous).GetManifestResourceStream('NimaRU.dll')
        if (!$stream) {throw 'The previous release has no translation payload'}
        $payload = 'work\package\NimaRU.dll'
        New-Item -ItemType Directory -Force 'work\package' | Out-Null
        try {
            $file = [IO.File]::Create("$PSScriptRoot\$payload")
            try { $stream.CopyTo($file) } finally { $file.Dispose() }
        } finally { $stream.Dispose() }
    } else {
        $payload = 'work\NimaRU.dll'
        $py = if (Test-Path 'work\env\Scripts\python.exe') { 'work\env\Scripts\python.exe' } else { 'python.exe' }
        & $py -X utf8 src\extract.py $Game
        if ($LASTEXITCODE) {throw 'Cannot read game assets'}
        $options = @()
        if ($Preview) { $options += '--preview' }
        & $py -X utf8 src\prepare.py @options
        if ($LASTEXITCODE) {throw 'Translation verification failed'}
        $managed = Join-Path $Game 'Am I Nima_Data\Managed'
        $references = @('mscorlib','System','System.Core','netstandard','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule') | ForEach-Object { "/r:$managed\$_.dll" }
        & $csc /nologo /noconfig /nostdlib /codepage:65001 /optimize+ /target:library /out:work\NimaRU.dll /resource:work\ru.gz,ru.gz @references src\Russian.cs src\Diary.cs src\MenuMarkers.cs
        if ($LASTEXITCODE) {throw 'Runtime build failed'}
    }
    & $csc /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu "/out:$out\AmINima-RU.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:lib\Mono.Cecil.dll /resource:lib\Mono.Cecil.dll,Mono.Cecil.dll /resource:lib\Mono.Cecil.LICENSE.txt,Mono.Cecil.LICENSE.txt "/resource:$payload,NimaRU.dll" /win32icon:src\AmINima-RU.ico src\Installer.cs src\Window.cs src\Rewrite.cs
    if ($LASTEXITCODE) {throw 'Patcher build failed'}
    if (!$Preview) {
        # Mono.Cecil and its license are embedded in the standalone installer.
        $exe = (Resolve-Path -LiteralPath "$out\AmINima-RU.exe").Path
        $version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
        $archive = "AmINima-RU-$version.zip"
        Compress-Archive -LiteralPath $exe -DestinationPath $archive -Force
        Write-Host "Built $archive"
    }
} finally {Pop-Location}
