# 검증할 C# 실행 파일을 리소스로 넣고 CLR 없이도 시작할 수 있는 Windows 실행 파일을 만듭니다.
param(
    [Parameter(Mandatory)][string] $Managed,
    [Parameter(Mandatory)][string] $Work
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$tools = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer'
$vswhere = Join-Path $tools 'vswhere.exe'
if (!(Test-Path -LiteralPath $vswhere)) { throw 'Install Visual Studio Build Tools with Desktop development with C++.' }
$setup = & $vswhere -latest -prerelease -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'VC\Auxiliary\Build\vcvarsamd64_x86.bat'
if (!$setup) { throw 'MSVC x86 tools, Windows SDK and .NET Framework 4.8 SDK are required.' }

$version = (Get-Item -LiteralPath $Managed).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a three-part product version.' }
$directory = (New-Item -ItemType Directory -Path $Work -Force).FullName
Copy-Item -LiteralPath $Managed -Destination (Join-Path $directory 'Widget.exe') -Force
foreach ($source in 'src\Bootstrap\Launcher.cpp','src\Bootstrap\Widget.cpp','src\Bootstrap\ResetCast.rc','brand\app.ico','app.manifest') {
    Copy-Item -LiteralPath (Join-Path $root $source) -Destination $directory -Force
}

$pathBefore = $env:Path
$setupBefore = $env:RC_SETUP
Push-Location -LiteralPath $directory
try {
    $env:Path = "$tools;$env:Path"
    $env:RC_SETUP = $setup
    $numbers = $version.Replace('.', ',')
    Set-Content -LiteralPath .\Version.h -Encoding ascii -Value "#define RC_NUMBERS $numbers,0",('#define RC_VERSION "' + $version + '"')
    # x86 빌드 하나로 32비트 Windows와 64비트 Windows를 지원합니다. VC++ 재배포 패키지는 필요 없습니다.
    $compile = 'cl /nologo /O1 /utf-8 /DUNICODE /D_UNICODE /Zl /GR- /GS /I"%windir%\Microsoft.NET\Framework\v4.0.30319" Launcher.cpp Widget.cpp ResetCast.res'
    $link = '/link /nodefaultlib /entry:Start /subsystem:windows /manifest:no /opt:ref /opt:icf /Brepro /out:ResetCast.exe'
    $libs = 'kernel32.lib user32.lib advapi32.lib shell32.lib ole32.lib oleaut32.lib comctl32.lib mscoree.lib libvcruntime.lib libcmt.lib'
    & $env:ComSpec /d /c ('call "%RC_SETUP%" >nul && rc /nologo ResetCast.rc && ' +
        "$compile $link $libs && dumpbin /nologo /dependents ResetCast.exe > imports.txt")
    if ($LASTEXITCODE -ne 0) { throw 'Could not build the Windows launcher.' }
    # 시작 시 CLR이나 별도 VC 런타임에 의존하면 미설치 안내까지 도달할 수 없습니다.
    if (Select-String -LiteralPath .\imports.txt -Pattern '(mscoree|clr|vcruntime\w*|msvcp\d+\w*)\.dll') {
        throw 'Launcher must start without .NET or the VC++ redistributable.'
    }
    $file = Get-Item -LiteralPath .\ResetCast.exe
    if ($file.VersionInfo.ProductVersion -cne $version -or $file.VersionInfo.ProductName -cne 'ResetCast') {
        throw 'Launcher version mismatch.'
    }
    # 바이트마다 문자 하나로 대응시켜, 시나리오 검사 대상이 변형 없이 내장되었는지 비교합니다.
    $binary = [Text.Encoding]::GetEncoding(28591)
    $image = $binary.GetString([IO.File]::ReadAllBytes($file.FullName))
    $payload = $binary.GetString([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath .\Widget.exe).Path))
    if ($image.IndexOf($payload, [StringComparison]::Ordinal) -lt 0) { throw 'Embedded assembly mismatch.' }
} finally {
    Pop-Location
    $env:Path = $pathBefore
    $env:RC_SETUP = $setupBefore
}
