param([string]$Game='D:\Steam\steamapps\common\Overcooked! 2')
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try{
    $managed=Join-Path $Game 'Overcooked2_Data\Managed'
    $core=Join-Path $Game 'BepInEx\core'
    $compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
    $plugin='EMC.DlcGrid'
    $stage="dist\BepInEx\plugins\$plugin"
    New-Item -Force -ItemType Directory -Path '.build',$stage |Out-Null
    function Invoke-GridCompiler {
        & $compiler /nologo /codepage:65001 /optimize+ @args
        if($LASTEXITCODE){throw 'Compiler failed'}
    }
    Invoke-GridCompiler /out:.build\LibraryTest.exe src\Library.cs tests\LibraryTest.cs
    & '.\.build\LibraryTest.exe'
    if($LASTEXITCODE){throw 'Layout checks failed'}
    Invoke-GridCompiler /out:.build\CatalogTest.exe src\Library.cs src\TabStrip.cs src\Catalog.cs tests\CatalogTest.cs
    & '.\.build\CatalogTest.exe'
    if($LASTEXITCODE){throw 'Catalog checks failed'}
    $uiFiles=Get-ChildItem src -Filter '*.cs' -File | Where-Object Name -NotIn @('Plugin.cs','CanvasArt.cs','NativeCards.cs') | ForEach-Object FullName
    Invoke-GridCompiler /out:.build\BrowserTest.exe tests\BrowserTest.cs tests\UiStubs.cs @uiFiles
    & '.\.build\BrowserTest.exe'
    if($LASTEXITCODE){throw 'Browser checks failed'}
    $refs=@('mscorlib','System','System.Core','Assembly-CSharp','Assembly-CSharp-firstpass','UnityEngine','UnityEngine.CoreModule','UnityEngine.TextRenderingModule','UnityEngine.InputModule','UnityEngine.IMGUIModule','UnityEngine.AnimationModule','UnityEngine.UI','UnityEngine.UIModule') |ForEach-Object {if(Test-Path "$managed\$_.dll"){"/reference:$managed\$_.dll"}}
    $files=Get-ChildItem src -File -Filter '*.cs'|ForEach-Object FullName
    & $compiler /nologo /target:library /noconfig /nostdlib+ /codepage:65001 /optimize+ @refs "/reference:$core\BepInEx.dll" "/reference:$core\0Harmony.dll" "/out:$stage\$plugin.dll" @files
    if($LASTEXITCODE){throw 'Plugin build failed'}
    Get-FileHash -LiteralPath "$stage\$plugin.dll" | Select-Object -ExpandProperty Hash
}finally{Pop-Location}
