# Run API (assumes API runs on localhost:5000)
param(
	[string]$ApiPath = "./CarRental.Api",
	[switch]$StartApi
)

# Start API
if ($StartApi) {
	Write-Host "Starting API (dotnet run --project $ApiPath) in background..."
	Start-Process -FilePath dotnet -ArgumentList "run --project $ApiPath" -NoNewWindow
	Start-Sleep -Seconds 2
}

# Sample search
$base = $env:CAR_RENTAL_API_URL
if (-not $base) { $base = 'http://localhost:5000' }
$from = (Get-Date).AddDays(10).ToString("o")
$to = (Get-Date).AddDays(13).ToString("o")
$fromEnc = [System.Uri]::EscapeDataString($from)
$toEnc = [System.Uri]::EscapeDataString($to)
$searchUrl = "$base/cars/search?pickup=London&from=$fromEnc&to=$toEnc"
Write-Host "Calling: $searchUrl"
try {
	$resp = Invoke-RestMethod -Uri $searchUrl -Method Get -ErrorAction Stop
	Write-Host "Search results:" -ForegroundColor Green
	$resp | ConvertTo-Json -Depth 5 | Write-Host
} catch {
	Write-Host "Search failed: $_" -ForegroundColor Red
}

# Sample booking (using PremiumDrive)
$booking = @{
	ProviderName = 'PremiumDrive'
	PickupLocation = 'Springfield'
	From = (Get-Date).AddDays(20).ToString("o")
	To = (Get-Date).AddDays(23).ToString("o")
	Category = 'Economy'
	DriverName = 'PowerShellTester'
	DocumentType = 'NationalId'
	DocumentNumber = 'PS123'
}

$bookUrl = "$base/cars/book"
Write-Host "Posting booking to: $bookUrl"
try {
	$resp = Invoke-RestMethod -Uri $bookUrl -Method Post -Body ($booking | ConvertTo-Json) -ContentType 'application/json' -ErrorAction Stop
	Write-Host "Booking response:" -ForegroundColor Green
	$resp | ConvertTo-Json -Depth 5 | Write-Host
} catch {
	Write-Host "Booking failed: $_" -ForegroundColor Red
}
