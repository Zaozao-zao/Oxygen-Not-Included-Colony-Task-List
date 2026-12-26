#requires -Version 5.1
<#
    一键构建「任务列表 · Colony Task List」模组。
    用法：
        ./Build.ps1                       构建并自动安装到 文档\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList
        ./Build.ps1 -NoInstall            只构建，不自动安装
        ./Build.ps1 -GamePath "D://SteamLibrary//steamapps//common//OxygenNotIncluded"
    产物：build\ColonyTaskList\（ColonyTaskList.dll + mod.yaml + mod_info.yaml + preview.png）
#>`
[CmdletBinding()]
param(
    [string]$GamePath,
    [switch]$NoInstall
)

$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$src = Join-Path $project 'src'
$out = Join-Path $project 'build\ColonyTaskList'
$modName = 'ColonyTaskList'

function Find-OniInstallation {
    param([string]$Hint)
    if ($Hint) {
        $hintExe = Join-Path $Hint 'OxygenNotIncluded.exe'
        if (Test-Path -LiteralPath $hintExe) { return (Get-Item -LiteralPath $Hint).FullName }
        throw "指定的 -GamePath 下没有 OxygenNotIncluded.exe：$Hint"
    }
    $roots = @(
        $env:ONI_GAME_PATH,
        (Get-ItemPropertyValue -Path 'HKCU:\Software\Valve\Steam' -Name 'SteamPath' -ErrorAction SilentlyContinue),
        (Get-ItemPropertyValue -Path 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -Name 'InstallPath' -ErrorAction SilentlyContinue),
        (Join-Path ${env:ProgramFiles(x86)} 'Steam')
    )
    foreach ($root in ($roots | Where-Object { $_ } | Select-Object -Unique)) {
        $libs = @($root)
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($line in (Get-Content -LiteralPath $vdf)) {
                if ($line -match '^\s*"path"\s+"([^"]+)"') { $libs += $Matches[1].Replace('\\', '\') }
            }
        }
        foreach ($lib in $libs) {
            $candidate = Join-Path $lib 'steamapps\common\OxygenNotIncluded'
            if (Test-Path -LiteralPath (Join-Path $candidate 'OxygenNotIncluded.exe')) {
                return (Get-Item -LiteralPath $candidate).FullName
            }
        }
    }
    throw '找不到《缺氧》（Steam 版）。请先安装游戏，或用 -GamePath 指定游戏目录。'
}

$game = Find-OniInstallation -Hint $GamePath
$managed = Join-Path $game 'OxygenNotIncluded_Data\Managed'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw "找不到 C# 编译器：$compiler" }

Write-Host "游戏目录 : $game"
New-Item -ItemType Directory -Force -Path $out | Out-Null

# 引用本机游戏安装目录里的程序集（含 UnityEngine.UI：KSelectable 实现 EventSystems 接口需要）
$refNames = @(
    'mscorlib', 'System', 'System.Core', 'netstandard',
    'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule',
    'UnityEngine.TextRenderingModule', 'UnityEngine.InputLegacyModule',
    'UnityEngine.UI', 'UnityEngine.UIModule', 'Unity.TextMeshPro',
    'UnityEngine.VideoModule', 'UnityEngine.AnimationModule',
    'Newtonsoft.Json', 'FMODUnity', 'com.rlabrecque.steamworks.net',
    'Assembly-CSharp', 'Assembly-CSharp-firstpass', '0Harmony'
)
$refs = @()
foreach ($n in $refNames) {
    $p = Join-Path $managed "$n.dll"
    if (-not (Test-Path -LiteralPath $p)) { throw "缺少引用程序集：$p" }
    $refs += ('/reference:"' + $p + '"')
}

$sources = @(Get-ChildItem -LiteralPath $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
$dll = Join-Path $out "$modName.dll"

& $compiler /noconfig /nostdlib /nologo /target:library /codepage:65001 ('/out:"' + $dll + '"') @refs @sources
if ($LASTEXITCODE -ne 0) { throw '编译失败，请查看上面的编译输出。' }

Copy-Item -LiteralPath (Join-Path $project 'mod.yaml') -Destination $out -Force
Copy-Item -LiteralPath (Join-Path $project 'mod_info.yaml') -Destination $out -Force
$preview = Join-Path $project 'preview.png'
if (Test-Path -LiteralPath $preview) { Copy-Item -LiteralPath $preview -Destination $out -Force }

Write-Host ''
Write-Host "构建完成：$dll"
Write-Host "模组目录  ：$out"

if (-not $NoInstall) {
    $docs = [Environment]::GetFolderPath('MyDocuments')
    $installDir = Join-Path $docs 'Klei\OxygenNotIncluded\mods\Local\ColonyTaskList'
    try {
        New-Item -ItemType Directory -Force -Path $installDir | Out-Null
        Copy-Item -Path (Join-Path $out '*') -Destination $installDir -Force
        Write-Host "已安装到  ：$installDir"
    } catch {
        Write-Warning "自动安装失败（游戏可能正在运行并占用 DLL）。请退出游戏后，把 $out 里的文件手动复制到 $installDir 。原因：$($_.Exception.Message)"
    }
}
Write-Host '启动游戏 → 模组 → 确认「任务列表 · Colony Task List」已勾选 → 读档，面板会直接出现在左侧；Ctrl+T 隐藏/显示。'
