# Quick Start Script for Airflow Dashboard
# This script helps set up the development environment

Write-Host "=== Airflow Dashboard - Quick Start ===" -ForegroundColor Cyan
Write-Host ""

# Check .NET SDK
Write-Host "Checking .NET SDK..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ .NET SDK found: $dotnetVersion" -ForegroundColor Green
} else {
    Write-Host "✗ .NET SDK not found. Please install .NET 8.0 SDK" -ForegroundColor Red
    exit 1
}

# Check Node.js
Write-Host "Checking Node.js..." -ForegroundColor Yellow
$nodeVersion = node --version 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Node.js found: $nodeVersion" -ForegroundColor Green
} else {
    Write-Host "✗ Node.js not found. Please install Node.js 18+" -ForegroundColor Red
    exit 1
}

# Check Python
Write-Host "Checking Python..." -ForegroundColor Yellow
$pythonVersion = python --version 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Python found: $pythonVersion" -ForegroundColor Green
} else {
    Write-Host "⚠ Python not found. Please install Python 3.9+" -ForegroundColor Yellow
    Write-Host "  You can still continue, but Python scripts won't work." -ForegroundColor Yellow
}

# Check Git
Write-Host "Checking Git..." -ForegroundColor Yellow
$gitVersion = git --version 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Git found: $gitVersion" -ForegroundColor Green
} else {
    Write-Host "✗ Git not found. Please install Git" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== Setting up Backend ===" -ForegroundColor Cyan
Set-Location "src\AirflowDashboard.Api"
Write-Host "Restoring .NET packages..." -ForegroundColor Yellow
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Failed to restore packages" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Packages restored" -ForegroundColor Green

Write-Host "Building project..." -ForegroundColor Yellow
dotnet build
if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Build failed" -ForegroundColor Red
    exit 1
}
Write-Host "✓ Build successful" -ForegroundColor Green
Set-Location "..\..\"

Write-Host ""
Write-Host "=== Setting up Frontend ===" -ForegroundColor Cyan
Set-Location "frontend"
if (Test-Path "node_modules") {
    Write-Host "node_modules already exists, skipping npm install..." -ForegroundColor Yellow
} else {
    Write-Host "Installing npm packages..." -ForegroundColor Yellow
    npm install
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Failed to install npm packages" -ForegroundColor Red
        exit 1
    }
    Write-Host "✓ Packages installed" -ForegroundColor Green
}
Set-Location "..\"

Write-Host ""
Write-Host "=== Checking Submodule ===" -ForegroundColor Cyan
if (Test-Path "ExternalModels\PythonModel\.git") {
    Write-Host "✓ Submodule already initialized" -ForegroundColor Green
} else {
    Write-Host "⚠ Submodule not initialized" -ForegroundColor Yellow
    Write-Host "  To add the submodule, run:" -ForegroundColor Yellow
    Write-Host "  git submodule add <repository-url> ExternalModels/PythonModel" -ForegroundColor Cyan
}

Write-Host ""
Write-Host "=== Setup Complete! ===" -ForegroundColor Green
Write-Host ""
Write-Host "To start the backend:" -ForegroundColor Yellow
Write-Host "  cd src\AirflowDashboard.Api" -ForegroundColor Cyan
Write-Host "  dotnet run" -ForegroundColor Cyan
Write-Host ""
Write-Host "To start the frontend (in a new terminal):" -ForegroundColor Yellow
Write-Host "  cd frontend" -ForegroundColor Cyan
Write-Host "  npm run dev" -ForegroundColor Cyan
Write-Host ""
Write-Host "Backend will run on: http://localhost:5000" -ForegroundColor Green
Write-Host "Frontend will run on: http://localhost:3000" -ForegroundColor Green

