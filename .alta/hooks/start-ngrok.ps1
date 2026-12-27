# Starts ngrok with DashStack's static free dev domain forwarding to the local webhook listener.
# Set the DASHSTACK_NGROK_DOMAIN user environment variable, or pass -Domain explicitly.
param(
    [int]$Port = 4567,
    [string]$Domain = $env:DASHSTACK_NGROK_DOMAIN
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($Domain)) {
    throw "DASHSTACK_NGROK_DOMAIN environment variable is not set. Set it in your User environment variables or pass -Domain '<your-domain>'."
}

Write-Host "Forwarding https://$Domain/webhook/github -> http://127.0.0.1:$Port/webhook/github"
ngrok http --url=$Domain $Port
