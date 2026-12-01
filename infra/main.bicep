@description('Globally unique lowercase name for the Cosmos DB account (3-44 characters).')
@minLength(3)
@maxLength(44)
param cosmosAccountName string

@description('Azure region for the Cosmos DB account and managed identity.')
param location string

@description('Name of the user-assigned identity attached to the API host.')
param managedIdentityName string = 'ipl-merchandise-api'

var databaseName = 'IplMerchandiseStore'
var cosmosDataContributorRoleId = '00000000-0000-0000-0000-000000000002'

var containers = [
  {
	name: 'Franchises'
	partitionKey: '/id'
	compositeIndexes: []
  }
  {
	name: 'Products'
	partitionKey: '/franchiseId'
	compositeIndexes: [
	  [
		{
		  path: '/name'
		  order: 'ascending'
		}
		{
		  path: '/id'
		  order: 'ascending'
		}
	  ]
	]
  }
  {
	name: 'Inventory'
	partitionKey: '/franchiseId'
	compositeIndexes: []
  }
  {
	name: 'InventoryAudits'
	partitionKey: '/franchiseId'
	compositeIndexes: []
  }
  {
	name: 'PriceAudits'
	partitionKey: '/franchiseId'
	compositeIndexes: []
  }
  {
	name: 'Customers'
	partitionKey: '/id'
	compositeIndexes: []
  }
  {
	name: 'Carts'
	partitionKey: '/customerId'
	compositeIndexes: []
  }
  {
	name: 'Orders'
	partitionKey: '/customerId'
	compositeIndexes: [
	  [
		{
		  path: '/createdAtUtc'
		  order: 'ascending'
		}
		{
		  path: '/id'
		  order: 'ascending'
		}
	  ]
	]
  }
  {
	name: 'ShippingRates'
	partitionKey: '/stateCode'
	compositeIndexes: []
  }
  {
	name: 'IdempotencyRecords'
	partitionKey: '/customerId'
	compositeIndexes: []
  }
]

// Serverless matches the application's create-database/container calls, which do not provision RU/s.
resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2026-03-15' = {
  name: cosmosAccountName
  location: location
  kind: 'GlobalDocumentDB'
  properties: {
	databaseAccountOfferType: 'Standard'
	locations: [
	  {
		locationName: location
		failoverPriority: 0
		isZoneRedundant: false
	  }
	]
	consistencyPolicy: {
	  defaultConsistencyLevel: 'Session'
	}
	capabilities: [
	  {
		name: 'EnableServerless'
	  }
	]
	disableLocalAuth: true
	publicNetworkAccess: 'Enabled'
	networkAclBypass: 'None'
	isVirtualNetworkFilterEnabled: false
	backupPolicy: {
	  type: 'Continuous'
	  continuousModeProperties: {
		tier: 'Continuous7Days'
	  }
	}
  }
}

resource apiIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' = {
  name: managedIdentityName
  location: location
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2026-03-15' = {
  parent: cosmosAccount
  name: databaseName
  properties: {
	resource: {
	  id: databaseName
	}
  }
}

resource cosmosContainers 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2026-03-15' = [for container in containers: {
  parent: database
  name: container.name
  properties: {
	resource: {
	  id: container.name
	  partitionKey: {
		paths: [container.partitionKey]
		kind: 'Hash'
		version: 2
	  }
	  defaultTtl: 0
	  indexingPolicy: {
		indexingMode: 'consistent'
		automatic: true
		includedPaths: [
		  {
			path: '/*'
		  }
		]
		excludedPaths: []
		compositeIndexes: container.compositeIndexes
	  }
	}
  }
}]

resource cartMutationLocks 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2026-03-15' = {
  parent: database
  name: 'CartMutationLocks'
  properties: {
	resource: {
	  id: 'CartMutationLocks'
	  partitionKey: {
		paths: [
		  '/customerId'
		]
		kind: 'Hash'
		version: 2
	  }
	  defaultTtl: -1
	  indexingPolicy: {
		indexingMode: 'consistent'
		automatic: true
		includedPaths: [
		  {
			path: '/*'
		  }
		]
		excludedPaths: []
	  }
	}
  }
}

// The API uses the pre-created schema and receives data-plane access only to its database.
resource apiDataRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2026-03-15' = {
  parent: cosmosAccount
  name: guid(cosmosAccount.id, apiIdentity.properties.principalId)
  dependsOn: [
	database
  ]
  properties: {
	principalId: apiIdentity.properties.principalId
	roleDefinitionId: '${cosmosAccount.id}/sqlRoleDefinitions/${cosmosDataContributorRoleId}'
	scope: '/dbs/${databaseName}'
  }
}

output cosmosAccountEndpoint string = cosmosAccount.properties.documentEndpoint
output cosmosDatabaseName string = databaseName
output apiManagedIdentityClientId string = apiIdentity.properties.clientId
output apiManagedIdentityPrincipalId string = apiIdentity.properties.principalId
