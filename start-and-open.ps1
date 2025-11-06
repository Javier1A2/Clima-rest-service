# start-and-open.ps1
# Stops previous WeatherDataset process (if any), builds the project, runs it and opens the browser.
$proj = Resolve-Path .\WeatherDataset.csproj
$baseUrl = 'http://localhost:5000'

# Stop previous dotnet process that runs WeatherDataset
Get-Process -Name dotnet -ErrorAction SilentlyContinue | ForEach-Object {
    try {
        $cmd = (Get-CimInstance Win32_Process -Filter "ProcessId=$($_.Id)").CommandLine
        if ($cmd -and $cmd -match 'WeatherDataset') {
            Write-Host "Stopping process Id=$($_.Id)"
            Stop-Process -Id $_.Id -Force
        }
    } catch { }
}

# Build
Write-Host 'Building project...'
dotnet build $proj -c Debug || exit 1

# Run in background and capture process
Write-Host 'Starting project...'
$proc = Start-Process -FilePath dotnet -ArgumentList 'run','--project',$proj -PassThru

Start-Sleep -Seconds 1
Write-Host "Opening browser $baseUrl"
Start-Process $baseUrl

Write-Host "App started (PID: $($proc.Id)). To stop: Stop-Process -Id $($proc.Id) -Force"
