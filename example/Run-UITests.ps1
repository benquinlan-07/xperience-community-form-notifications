# =============================================================================
# UI Test Runner Script
# =============================================================================
# This script starts the DancingGoat website, runs UI tests against it,
# and then cleans up by stopping the website and restoring the original location.
# =============================================================================

# Configuration
$originalLocation = Get-Location
$projectPath = Join-Path $PSScriptRoot "DancingGoat"
$repositoryRoot = $PSScriptRoot
while ($repositoryRoot -and -not (Test-Path (Join-Path $repositoryRoot "src\XperienceCommunity.FormNotifications.sln"))) {
    $parent = Split-Path -Parent $repositoryRoot
    if ($parent -eq $repositoryRoot) {
        $repositoryRoot = $null
        break
    }
    $repositoryRoot = $parent
}
if (-not $repositoryRoot) {
    throw "Could not locate the repository root from $PSScriptRoot."
}
$testProjectPath = Join-Path $repositoryRoot "src\XperienceCommunity.FormNotifications.UITests"
$websiteStartupTimeoutSeconds = 60
$websiteOutputPath = Join-Path $env:TEMP "xperience-form-notifications-website-$PID.log"
$websiteErrorPath = Join-Path $env:TEMP "xperience-form-notifications-website-error-$PID.log"
$testExitCode = 1

try {
    Write-Host "Starting UI test execution..." -ForegroundColor Green
    
    # =============================================================================
    # Step 1: Start the website
    # =============================================================================
    Write-Host "Navigating to project directory: $projectPath" -ForegroundColor Yellow
    Set-Location -Path $projectPath
    
    Write-Host "Starting the website..." -ForegroundColor Yellow
    $websiteProcess = Start-Process -FilePath "dotnet" `
        -ArgumentList "run --no-build --launch-profile DancingGoat" `
        -RedirectStandardOutput $websiteOutputPath `
        -RedirectStandardError $websiteErrorPath `
        -PassThru

    $websiteStarted = $false
    for ($attempt = 1; $attempt -le $websiteStartupTimeoutSeconds; $attempt++) {
        $websiteProcess.Refresh()
        if ($websiteProcess.HasExited) {
            throw "Website exited during startup with code $($websiteProcess.ExitCode). Error output: $(Get-Content -Path $websiteErrorPath -Raw -ErrorAction SilentlyContinue)"
        }

        if (Test-NetConnection -ComputerName "localhost" -Port 53370 -InformationLevel Quiet -WarningAction SilentlyContinue) {
            $websiteStarted = $true
            break
        }

        Start-Sleep -Seconds 1
    }

    if (-not $websiteStarted) {
        throw "Website did not start within $websiteStartupTimeoutSeconds seconds."
    }
    
    # =============================================================================
    # Step 2: Run the UI tests
    # =============================================================================
    Write-Host "Navigating to test project directory: $testProjectPath" -ForegroundColor Yellow
    Set-Location -Path $testProjectPath
    
    # Create test results directory
    $testResultsParentDir = Join-Path $PSScriptRoot "UI-TestResults"
    if (!(Test-Path $testResultsParentDir)) {
        New-Item -ItemType Directory -Path $testResultsParentDir -Force | Out-Null
    }
    
    $timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
    $testResultsDir = Join-Path $testResultsParentDir $timestamp
    if (!(Test-Path $testResultsDir)) {
        New-Item -ItemType Directory -Path $testResultsDir -Force | Out-Null
    }

    $logFile = Join-Path $testResultsDir "test-output-$timestamp.log"
    $trxFile = Join-Path $testResultsDir "test-results-$timestamp.trx"
    $htmlReport = Join-Path $testResultsDir "test-report-$timestamp.html"
    
    Write-Host "Running UI tests..." -ForegroundColor Yellow
    Write-Host "Test output will be saved to: $logFile" -ForegroundColor Cyan
    Write-Host "Test results will be saved to: $trxFile" -ForegroundColor Cyan
    
    # Run tests with detailed output and multiple result formats
    dotnet test --logger "console;verbosity=detailed" --logger "trx;LogFileName=$trxFile" --logger "html;LogFileName=$htmlReport" *>&1 | Tee-Object -FilePath $logFile
    
    $testExitCode = $LASTEXITCODE
    
    if ($testExitCode -eq 0) {
        Write-Host "✅ UI tests completed successfully!" -ForegroundColor Green
    } else {
        Write-Host "❌ Some tests failed (Exit Code: $testExitCode)" -ForegroundColor Red
        Write-Host "Check the log file for details: $logFile" -ForegroundColor Yellow
    }
    
    Write-Host "📊 Test Results Summary:" -ForegroundColor Cyan
    Write-Host "  - Console Output: $logFile" -ForegroundColor White
    Write-Host "  - TRX Results:    $trxFile" -ForegroundColor White
    Write-Host "  - HTML Report:    $htmlReport" -ForegroundColor White
}
finally {
    # =============================================================================
    # Step 3: Cleanup
    # =============================================================================
    Write-Host "Cleaning up..." -ForegroundColor Yellow
    
    # Stop the website process
    if ($websiteProcess -and !$websiteProcess.HasExited) {
        Write-Host "Stopping website process (ID: $($websiteProcess.Id))..." -ForegroundColor Yellow
        Stop-Process -Id $websiteProcess.Id -Force
        Write-Host "Website process stopped." -ForegroundColor Yellow
    }
    
    # Return to the original location
    Write-Host "Returning to original location..." -ForegroundColor Yellow
    Set-Location -Path $originalLocation

    Remove-Item -Path $websiteOutputPath, $websiteErrorPath -Force -ErrorAction SilentlyContinue
    
    Write-Host "Cleanup completed. Script finished successfully!" -ForegroundColor Green
}

exit $testExitCode
