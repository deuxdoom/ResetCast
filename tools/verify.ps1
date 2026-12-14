# 저장소 루트와 빌드 결과만 사용합니다. 테스트는 실제 네트워크에 연결하지 않습니다.
param(
    [string] $Output = (Join-Path $PSScriptRoot '..\dist'),
    [string] $Artifacts = (Join-Path ([IO.Path]::GetTempPath()) 'ResetCast\verified')
)
$ErrorActionPreference = 'Stop'
$Output = [IO.Path]::GetFullPath($Output)
$Artifacts = [IO.Path]::GetFullPath($Artifacts)
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..')
try {
    dotnet build tools/tests/ResetCast.Tests.csproj -c Release -p:PackagedWidget=true --artifacts-path $Artifacts
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }

    $managed = Join-Path $Artifacts 'bin\ResetCast\release\ResetCast.exe'
    $tests = Join-Path $Artifacts 'bin\ResetCast.Tests\release'
    if ((Get-FileHash -LiteralPath $managed).Hash -ne (Get-FileHash -LiteralPath (Join-Path $tests 'ResetCast.exe')).Hash) {
        throw 'Scenario tests must use the packaged assembly'
    }
    $work = Join-Path $Artifacts 'bootstrap'
    & "$PSScriptRoot\build-host.ps1" -Managed $managed -Work $work
    $exe = Join-Path $work 'ResetCast.exe'
    $process = Start-Process -FilePath $exe -ArgumentList '--selftest' -WindowStyle Hidden -PassThru
    try {
        if (-not $process.WaitForExit(30000)) {
            $process.Kill()
            throw 'Self-test timed out'
        }
        if ($process.ExitCode -ne 0) { throw 'Fixture checks failed' }
    } finally { $process.Dispose() }

    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    $runner = Join-Path $tests 'ResetCast.Tests.exe'
    & $runner
    if ($LASTEXITCODE -ne 0) { throw 'Scenario checks failed' }

    $size = (Get-Item -LiteralPath $exe).Length
    if ($size -ge 200000) { throw "ResetCast.exe must be under 200,000 bytes ($size bytes)" }
    New-Item -ItemType Directory -Path $Output -Force | Out-Null
    $destination = Join-Path $Output 'ResetCast.exe'
    Copy-Item -LiteralPath $exe -Destination $destination -Force
    if ((Get-FileHash -LiteralPath $destination).Hash -ne $hash) { throw 'Copy checksum mismatch' }
    Write-Output "$destination   $size bytes   $hash"
} finally {
    Pop-Location
}
