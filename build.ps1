$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$scratch = Join-Path $env:TEMP "agentpulse_build"
New-Item -ItemType Directory -Force -Path $scratch | Out-Null

Write-Host "1/3 Running unit tests..."
dotnet restore (Join-Path $root "tests\AgentPulse.Tests\AgentPulse.Tests.csproj") --configfile (Join-Path $root "NuGet.Config")
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed with exit code $LASTEXITCODE" }
dotnet run --project (Join-Path $root "tests\AgentPulse.Tests\AgentPulse.Tests.csproj") --no-restore -c Release
if ($LASTEXITCODE -ne 0) { throw "Unit tests failed with exit code $LASTEXITCODE" }

Write-Host "2/3 Publishing self-contained win-x64 single-file AgentPulse.exe..."
$pubDir = Join-Path $scratch "publish"
dotnet publish (Join-Path $root "src\AgentPulse\AgentPulse.csproj") -c Release -r win-x64 --self-contained true `
  --source https://api.nuget.org/v3/index.json `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
  -o $pubDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$distDir = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$exeDest = Join-Path $distDir "AgentPulse.exe"
Copy-Item -LiteralPath (Join-Path $pubDir "AgentPulse.exe") -Destination $exeDest -Force

$hash = (Get-FileHash -LiteralPath $exeDest -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  AgentPulse.exe" | Set-Content -LiteralPath (Join-Path $distDir "SHA256SUMS.txt") -Encoding UTF8
Write-Host "3/3 Done! -> $exeDest (SHA256: $hash)"
