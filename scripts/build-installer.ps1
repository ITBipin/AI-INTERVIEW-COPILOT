# AI Interview Copilot - Production Release Build & Packaging Script
# Prerequisites: .NET 10 SDK

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$OutputDir = "./artifacts/publish"
)

$ErrorActionPreference = "Stop"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Building AI Interview Copilot - Release Package ($Runtime) " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Clean previous publish artifacts
if (Test-Path $OutputDir) {
    Remove-Item -Recurse -Force $OutputDir
}

# 2. Run Tests
Write-Host "`n[1/3] Running automated unit and integration tests..." -ForegroundColor Yellow
dotnet test AIInterviewCopilot.sln --configuration $Configuration --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Error "Tests failed. Aborting release build."
}

# 3. Publish Desktop Application
Write-Host "`n[2/3] Publishing WPF Desktop Application ($Runtime)..." -ForegroundColor Yellow
dotnet publish src/AIInterviewCopilot.Desktop/AIInterviewCopilot.Desktop.csproj `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained false `
    --output $OutputDir `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true

# 4. Verification
Write-Host "`n[3/3] Verifying release package..." -ForegroundColor Yellow
$exePath = Join-Path $OutputDir "AIInterviewCopilot.Desktop.exe"
if (Test-Path $exePath) {
    $size = (Get-Item $exePath).Length / 1MB
    Write-Host "SUCCESS: Executable generated at: $exePath ($([math]::Round($size, 2)) MB)" -ForegroundColor Green
    Write-Host "Run the application via: & '$exePath'" -ForegroundColor Cyan
} else {
    Write-Error "Published executable not found."
}

