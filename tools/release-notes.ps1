# 최신 버전의 각 항목을 한 줄씩 옮기고 들여쓴 상세 설명은 변경 이력에 남깁니다.
# ./tools/release-notes.ps1 로 갱신하고 -Check 로 저장된 파일을 확인합니다.
param(
    [switch] $Check,
    [string] $Tag,
    [string] $Executable
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = [xml](Get-Content -LiteralPath (Join-Path $root 'ResetCast.csproj') -Raw -Encoding utf8)
$version = $project.Project.PropertyGroup.Version
$source = Join-Path $root 'changelog.md'
$output = Join-Path $root 'release.md'
$utf8 = [Text.UTF8Encoding]::new($false, $true)

$log = [IO.File]::ReadAllText($source, $utf8).Replace("`r`n", "`n")
$sections = $log -csplit '(?m)^## '
if ($sections.Count -lt 2) { throw 'changelog.md에 버전 항목이 필요합니다.' }
$entry = $sections[1].Trim() -csplit '(?m)^### '
if ($entry[0].Trim() -cnotmatch '^\[(\d+\.\d+\.\d+)\] - (배포예정|\d{4}-\d{2}-\d{2})$') {
    throw '최신 버전 제목에는 배포예정 또는 배포일(YYYY-MM-DD)을 적어 주세요.'
}
$latest = $Matches[1]
$pending = $Matches[2] -ceq '배포예정'
if ($pending) {
    if ($Tag) { throw '태그를 배포하기 전에 changelog.md의 배포예정을 실제 날짜로 바꿔 주세요.' }
} else {
    $null = [DateTime]::ParseExact($Matches[2], 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)
}
if ($version -cne $latest) { throw "프로젝트 버전($version)과 변경 이력($latest)이 다릅니다." }
if ($Tag -and $Tag -cne "v$version") { throw "태그($Tag)와 프로젝트 버전(v$version)이 다릅니다." }
if ($Executable -and (Get-Item -LiteralPath $Executable).VersionInfo.ProductVersion -cne $version) {
    throw "실행 파일의 제품 버전이 $version 버전과 다릅니다."
}

$headings = @{
    Added      = '✨ 새 기능'
    Changed    = '🔄 변경'
    Deprecated = '⏳ 지원 종료 예정'
    Removed    = '🗑️ 삭제'
    Fixed      = '🛠️ 수정'
    Security   = '🔐 보안'
}
$lines = [Collections.Generic.List[string]]::new()
if ($pending) { $lines.Add("## [$version] - 배포예정") }
else { $lines.Add("## 🚀 What's New in $version") }
if ($entry.Count -lt 2) { throw '최신 버전의 변경 사항이 비어 있습니다.' }
for ($i = 1; $i -lt $entry.Count; $i++) {
    $group = $entry[$i].Trim() -split "`n"
    $kind = $group[0].Trim()
    if (!$headings.ContainsKey($kind)) { throw "지원하지 않는 변경 유형입니다. $kind" }
    $lines.Add('')
    $lines.Add("### $($headings[$kind])")
    $lines.Add('')
    $start = $lines.Count
    foreach ($item in ($group | Select-Object -Skip 1)) {
        if ($item -match '^(\s|$|\[.+\]:)') { continue }
        if ($item -notmatch '^- \*\*(.+?)\*\*\s+(\S.*)$') {
            throw "각 기능은 '- **기능명** 쉬운 설명' 형식으로 한 줄에 작성하세요. $item"
        }
        $lines.Add("- **$($Matches[1])**　$($Matches[2].TrimEnd())")
    }
    if ($lines.Count -eq $start) { throw "변경 항목이 없습니다. $kind" }
}

$repo = 'https://github.com/deuxdoom/ResetCast'
if ($pending) {
    $lines.Add('')
    $lines.Add("[현재 공개 버전]($repo/releases/latest) · [전체 변경 기록](changelog.md)")
} else {
    $download = "$repo/releases/download/v$version"
    $lines.AddRange([string[]]@(
        '',
        '---',
        '',
        '### 📦 설치 방법',
        '',
        "[ResetCast.exe]($download/ResetCast.exe)를 쓰기 가능한 폴더에 저장하고 실행하세요. 설정 파일은 같은 폴더에 자동으로 생깁니다.",
        '전체 리셋 알림은 바로 받을 수 있습니다. 내 한도도 보려면 [Codex CLI](https://developers.openai.com/codex/cli/)에 로그인하세요.',
        '',
        '### 🔐 파일 검증',
        '',
        "PowerShell에서 ``Get-FileHash .\ResetCast.exe -Algorithm SHA256``을 실행하고 [SHA256SUMS.txt]($download/SHA256SUMS.txt)의 값과 비교하세요.",
        '',
        "**💬 [질문과 제보]($repo/issues)** · **🔍 [전체 변경 기록]($repo/blob/v$version/changelog.md)**"
    ))
}
$content = ($lines -join "`n") + "`n"
if ($Check) {
    if (!(Test-Path -LiteralPath $output -PathType Leaf) -or
        [IO.File]::ReadAllText($output, $utf8).Replace("`r`n", "`n") -cne $content) {
        throw 'release.md가 변경 이력과 다릅니다. ./tools/release-notes.ps1 을 실행해 갱신하세요.'
    }
} else {
    [IO.File]::WriteAllText($output, $content, $utf8)
}
Write-Output "ResetCast v$version · release.md"
