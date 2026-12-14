# 저장소 루트와 빌드 결과만 사용합니다. 테스트는 실제 네트워크에 연결하지 않습니다.
param([string] $Output = (Join-Path $PSScriptRoot '..\bin\verified'))
$ErrorActionPreference = 'Stop'
$Output = [IO.Path]::GetFullPath($Output)
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..')
try {
    dotnet build tools/tests/ResetCast.Tests.csproj -c Release --artifacts-path $Output
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }

    $exe = Join-Path $Output 'bin\ResetCast\release\ResetCast.exe'
    $tests = Join-Path $Output 'bin\ResetCast.Tests\release'
    $process = Start-Process -FilePath $exe -ArgumentList '--selftest' -WindowStyle Hidden -PassThru
    try {
        if (-not $process.WaitForExit(30000)) {
            $process.Kill()
            throw 'Self-test timed out'
        }
        if ($process.ExitCode -ne 0) { throw 'Fixture checks failed' }
    } finally { $process.Dispose() }

    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $tests 'ResetCast.exe')).Hash) {
        throw 'Scenario tests must use the same binary'
    }
    & (Join-Path $tests 'ResetCast.Tests.exe')
    if ($LASTEXITCODE -ne 0) { throw 'Scenario checks failed' }

    $size = (Get-Item -LiteralPath $exe).Length
    if ($size -gt 150KB) { throw "ResetCast.exe exceeds 150 KiB ($size bytes)" }
    if ($size -gt 100KB) { Write-Warning 'Above the 100 KiB target' }
    $release = Join-Path $Output 'release'
    New-Item -ItemType Directory -Path $release -Force | Out-Null
    Copy-Item -LiteralPath $exe -Destination $release
    $pet = Join-Path $release 'ResetCast-Pet.zip'
    Compress-Archive -LiteralPath 'brand\pets\resetcast' -DestinationPath $pet -Force
    $petHash = (Get-FileHash -LiteralPath $pet).Hash
    @("$hash  ResetCast.exe", "$petHash  ResetCast-Pet.zip") |
        Set-Content -LiteralPath (Join-Path $release 'SHA256SUMS.txt') -Encoding ascii
    Write-Output "$size bytes   $hash"
} finally {
    Pop-Location
}
