param([string]$Game='D:\Steam\steamapps\common\Overcooked! 2',[switch]$SkipBuild)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if(!$SkipBuild){ & .\build.ps1 -Game $Game }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    New-Item -Path '发布' -ItemType Directory -Force |Out-Null
    $dll=(Resolve-Path -LiteralPath 'dist\BepInEx\plugins\EMC.DlcGrid\EMC.DlcGrid.dll').Path
    $version=[Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
    $dest=Join-Path $PSScriptRoot "发布\EMC.DlcGrid-$version.zip"
    # OC2ModManager 2.6.3 maps the one top-level MOD directory to BepInEx/plugins.
    $entries=[ordered]@{'EMC.DlcGrid/EMC.DlcGrid.dll'=$dll}
    $temp=Join-Path $PSScriptRoot ('.build\cards-'+[guid]::NewGuid().ToString('N')+'.zip')
    $z=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
    try {
        foreach($name in $entries.Keys) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,(Resolve-Path -LiteralPath $entries[$name]).Path,$name)
        }
    } finally {$z.Dispose()}
    $z=[IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if($z.Entries.Count -ne $entries.Count){throw 'Unexpected files'}
        foreach($name in $entries.Keys){
            $s=$z.GetEntry($name).Open()
            try {if((Get-FileHash -InputStream $s).Hash -ne (Get-FileHash -LiteralPath $entries[$name]).Hash){throw 'ZIP content differs'}}
            finally {$s.Dispose()}
        }
    } finally {$z.Dispose()}
    Move-Item -LiteralPath $temp -Destination $dest -Force
    Get-FileHash -LiteralPath $dest
} finally {Pop-Location}
