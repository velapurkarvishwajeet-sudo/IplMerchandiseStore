[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repositoryRoot 'src\IplMerchandise.Api\IplMerchandise.Api.csproj'
$integrationProject = Join-Path $repositoryRoot 'tests\IplMerchandise.Integration.Tests\IplMerchandise.Integration.Tests.csproj'

function Read-RequiredText {
	param([Parameter(Mandatory = $true)][string]$Prompt)

	while ($true) {
		$value = (Read-Host $Prompt).Trim()
		if (-not [string]::IsNullOrWhiteSpace($value)) {
			return $value
		}
		Write-Host 'A value is required.' -ForegroundColor Yellow
	}
}

function Read-RequiredSecret {
	param([Parameter(Mandatory = $true)][string]$Prompt)

	while ($true) {
		$secureValue = Read-Host $Prompt -AsSecureString
		if ($null -ne $secureValue -and $secureValue.Length -gt 0) {
			$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureValue)
			try {
				return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
			}
			finally {
				[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
			}
		}
		Write-Host 'A value is required.' -ForegroundColor Yellow
	}
}

function Get-UserSecretsFile {
	param([Parameter(Mandatory = $true)][string]$ProjectPath)

	if (-not (Test-Path -LiteralPath $ProjectPath)) {
		throw "Project file was not found: $ProjectPath"
	}

	[xml]$projectXml = Get-Content -LiteralPath $ProjectPath -Raw
	$userSecretsIdNode = $projectXml.SelectSingleNode('//UserSecretsId')
	if ($null -eq $userSecretsIdNode -or [string]::IsNullOrWhiteSpace($userSecretsIdNode.InnerText)) {
		throw "No UserSecretsId is configured in $ProjectPath"
	}

	$secretsDirectory = Join-Path $env:APPDATA (Join-Path 'Microsoft\UserSecrets' $userSecretsIdNode.InnerText.Trim())
	if (-not (Test-Path -LiteralPath $secretsDirectory)) {
		New-Item -ItemType Directory -Path $secretsDirectory -Force | Out-Null
	}
	return Join-Path $secretsDirectory 'secrets.json'
}

function Save-UserSecrets {
	param(
		[Parameter(Mandatory = $true)][string]$ProjectPath,
		[Parameter(Mandatory = $true)][string]$JsonContent
	)

	$secretsPath = Get-UserSecretsFile -ProjectPath $ProjectPath
	$tempPath = "$secretsPath.$([Guid]::NewGuid().ToString('N')).tmp"
	$encoding = New-Object -TypeName System.Text.UTF8Encoding -ArgumentList $false
	try {
		[System.IO.File]::WriteAllText($tempPath, $JsonContent, $encoding)
		Move-Item -LiteralPath $tempPath -Destination $secretsPath -Force
	}
	finally {
		if (Test-Path -LiteralPath $tempPath) {
			Remove-Item -LiteralPath $tempPath -Force
		}
	}
	return $secretsPath
}

if (-not (Test-Path -LiteralPath $apiProject) -or -not (Test-Path -LiteralPath $integrationProject)) {
	throw 'Run this script from a checkout containing the API and integration-test projects.'
}

Write-Host ''
Write-Host 'IPL Merchandise Store local secrets setup' -ForegroundColor Cyan
Write-Host 'The API and integration-test User Secrets files will be replaced with only the exact properties requested below.'
Write-Host 'Secret prompts are hidden. Existing entries in these two files will be cleared; save any values you need before continuing.'
Write-Host ''
Write-Host 'API Cosmos connection string example:' -ForegroundColor Cyan
Write-Host '  AccountEndpoint=https://localhost:8081/;AccountKey=<emulator-key>;DisableServerCertificateValidation=True;'
Write-Host 'Use your actual Cosmos Emulator or Azure account endpoint and key. Paste the complete value without quotes.'
$cosmosConnectionString = Read-RequiredSecret 'API ConnectionStrings:CosmosDb'
Write-Host ''
Write-Host 'SQL Server Identity connection string example:' -ForegroundColor Cyan
Write-Host '  Server=localhost;Database=IplMerchandiseIdentity;Trusted_Connection=True;TrustServerCertificate=True'
Write-Host 'For SQL authentication, use Server=localhost;Database=IplMerchandiseIdentity;User Id=<user>;Password=<password>;TrustServerCertificate=True'
$identityConnectionString = Read-RequiredSecret 'API ConnectionStrings:IdentityDb'
Write-Host ''
Write-Host 'JWT signing key must be at least 32 UTF-8 bytes. The short sample key is not long enough for this API.' -ForegroundColor Yellow
Write-Host 'Generate a suitable random value in another PowerShell window:' -ForegroundColor Cyan
Write-Host '  $b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)'
$jwtSecret = Read-RequiredSecret 'API Jwt:SecretKey'
if ([System.Text.Encoding]::UTF8.GetByteCount($jwtSecret) -lt 32) {
	throw 'JWT signing key must contain at least 32 UTF-8 bytes; no secrets were written.'
}
Write-Host ''
Write-Host 'Admin bootstrap email example: admin@your-development-domain.example' -ForegroundColor Cyan
$adminEmail = Read-RequiredText 'API AdminBootstrap:Email'
if ($adminEmail -notmatch '^[^\s@]+@[^\s@]+\.[^\s@]+$') {
	throw 'Enter a valid Admin email address; no secrets were written.'
}
Write-Host 'Admin password must have at least 8 characters, uppercase, lowercase, a digit, and a symbol.' -ForegroundColor Cyan
$adminPassword = Read-RequiredSecret 'API AdminBootstrap:Password'
if ($adminPassword.Length -lt 8 -or
	$adminPassword -cnotmatch '[A-Z]' -or
	$adminPassword -cnotmatch '[a-z]' -or
	$adminPassword -cnotmatch '[0-9]' -or
	$adminPassword -cnotmatch '[^a-zA-Z0-9]') {
	throw 'Admin password must satisfy the Identity password policy; no secrets were written.'
}
$confirmAdminPassword = Read-RequiredSecret 'Confirm API AdminBootstrap:Password'
if ($adminPassword -cne $confirmAdminPassword) {
	throw 'The Admin password entries do not match; no secrets were written.'
}

Write-Host ''
Write-Host 'Integration tests use the IplMerchandiseStore database and can create/delete test documents.'
Write-Host 'Integration Cosmos connection example:' -ForegroundColor Cyan
Write-Host '  AccountEndpoint=https://localhost:8081/;AccountKey=<test-emulator-key>;DisableServerCertificateValidation=True;'
$testCosmosConnectionString = Read-RequiredSecret 'Integration-test ConnectionStrings:CosmosDb'

$apiSecrets = [ordered]@{
	'Jwt:SecretKey' = $jwtSecret
	'ConnectionStrings:IdentityDb' = $identityConnectionString
	'ConnectionStrings:CosmosDb' = $cosmosConnectionString
	AdminBootstrap = [ordered]@{
		Email = $adminEmail
		Password = $adminPassword
	}
}
$integrationTestSecrets = [ordered]@{
	'ConnectionStrings:CosmosDb' = $testCosmosConnectionString
}
$apiJson = ConvertTo-Json -InputObject $apiSecrets -Depth 5
$integrationTestJson = ConvertTo-Json -InputObject $integrationTestSecrets -Depth 5

$apiSecretsPath = Save-UserSecrets -ProjectPath $apiProject -JsonContent $apiJson
$testSecretsPath = Save-UserSecrets -ProjectPath $integrationProject -JsonContent $integrationTestJson

Write-Host ''
Write-Host 'Setup complete. Secret values were not displayed.' -ForegroundColor Green
Write-Host "API secrets store: $apiSecretsPath"
Write-Host "Integration-test secrets store: $testSecretsPath"
Write-Host 'Start the API once to create/assign the configured Admin account.'
Write-Host 'After successful first startup, remove AdminBootstrap:Password from API User Secrets; keep the password in a password manager.'
Write-Host 'Integration repository tests use Cosmos DB and may create/delete test documents. Run them only against a dedicated development/test database.'
