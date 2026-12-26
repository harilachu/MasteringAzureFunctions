# <img src="assets/icons/function-apps.svg" width="32" height="32" alt="Icon" /> Mastering Azure Functions

Udemy Course solution demonstrating Azure Functions with the **C# isolated worker model**. The solution is under [`hellow-world-functions`](hellow-world-functions/) and contains the Functions app and a Service Bus message seeder.

 <img src="assets/icons/microsoft-dot-net-icon.svg" width="48" height="48" alt="DotNet" />
 <img src="assets/icons/vs-code-svgrepo-com.svg" width="48" height="48" alt="VsCode" />
 <img src="assets/icons/visual-studio-svgrepo-com.svg" width="48" height="48" alt="VisualStudio" />
 <img src="assets/icons/azure-svgrepo-com.svg" width="48" height="48" alt="Azure" />
 <img src="assets/icons/event-grid-topics.svg" width="48" height="48" alt="EventGrid" />
 <img src="assets/icons/azure-cosmos-db.svg" width="48" height="48" alt="CosmosDB" />
 <img src="assets/icons/azure-service-bus.svg" width="48" height="48" alt="ServiceBus" />



## 📂 Projects

🟢 **`hellow-world-functions/hellow-world-functions`** — Azure Functions app targeting <img src="assets/icons/microsoft-dot-net-icon.svg" width="16" height="16" alt="Icon" /> .NET 10 / Functions v4, with HTTP, Timer, Event Grid, Cosmos DB, and Service Bus triggers.

🔵 **`hellow-world-functions/FinTechLedger.Seeder`** — Console app that sends sample ledger messages to an Azure Service Bus queue using Microsoft Entra ID credentials.


### <img src="assets/icons/function-apps.svg" width="24" height="24" alt="Icon" /> Function examples

| Function name | Trigger type |
| --- | --- |
| 🌐 `httpget` | HTTP (GET) |
| 🌐 `httppost` | HTTP (POST) |
| 🌐 `GetBooksFunction` | HTTP (GET) |
| 🌐 `TranslateNoteFunction` | HTTP (POST) |
| <img src="assets/icons/azure-cosmos-db.svg" width="16" height="16" alt="Icon" /> `NoteChangeTrigger` | Cosmos DB change feed |
| 🕐 `PlanChangeTimerFunction` | Timer (every minute; `0 */1 * * * *`) |
| <img src="assets/icons/event-grid-topics.svg" width="16" height="16" alt="Icon" /> `SalesReportIngestionFunction` | Event Grid |
| <img src="assets/icons/azure-service-bus.svg" width="16" height="16" alt="Icon" /> `LedgerEntryProcessorFunction` | Service Bus queue (session-enabled) |
| <img src="assets/icons/azure-service-bus.svg" width="16" height="16" alt="Icon" /> `LedgerDeadLetterMonitorFunction` | Service Bus dead-letter queue |

---

## 🖥️ Run the Functions app locally

| Prerequisites |
| --- |
| .NET 10 SDK |
| Azure Functions Core Tools v4 |
| Azurite (for local Azure Storage emulation) ||
| Services required by the functions you want to run |

> ℹ️ Azure Storage bindings can use Azurite locally. Cosmos DB, Service Bus, Event Grid, and Translator examples need their corresponding local emulators or Azure resources and valid configuration.

1. Create `hellow-world-functions/hellow-world-functions/local.settings.json` using the sample below. Replace sample credentials and endpoints with your own values where needed. Keep this file local; do not commit real secrets.
2. From the repository root, start the app:

   ```sh
   cd hellow-world-functions/hellow-world-functions
   func start
   ```

   Alternatively, run it with `dotnet run` from the Functions project directory.

The Functions host uses port `7060` by default in the sample settings. HTTP trigger routes use the `/api` prefix.

### <img src="assets/icons/json-parsing-svgrepo-com.svg" width="24" height="24" alt="Icon" /> Sample `local.settings.json`

This is a sanitized, valid JSON example. 🔐 Secret values are placeholders; the other setting names and non-secret sample values follow the project settings.

```json
{
  "IsEncrypted": false,
  "Values": {
	"AzureWebJobsStorage": "UseDevelopmentStorage=true",
	"FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
	"AzureWebJobsDashboard": "UseDevelopmentStorage=true",
	"MyBindingConnection": "<sample-connection-string>",
	"ExternalApi__BaseUrl": "https://api.example.com/v1",
	"ImportsStorageConnection": "UseDevelopmentStorage=true",
	"ImportsContainerName": "imports",
	"ValidSalesTableName": "ValidSales",
	"ValidationReportTableName": "ValidationReports",
	"APPLICATIONINSIGHTS_CONNECTION_STRING": "<sample-application-insights-connection-string>",
	"CosmosDbConnection": "<sample-cosmos-db-connection-string>",
	"TranslatorEndpoint": "https://api.cognitive.microsofttranslator.com/",
	"TranslatorKey": "<sample-translator-key>",
	"TranslatorRegion": "eastus",
	"TranslateFunctionUrl": "http://localhost:7060/api/translate",
	"ServiceBusConnection__fullyQualifiedNamespace": "FinTechLedger.servicebus.windows.net"
  },
  "ConnectionStrings": {
	"SQLConnectionString": "<sample-sql-connection-string>"
  },
  "Host": {
	"LocalHttpPort": 7071,
	"CORS": "*",
	"CORSCredentials": false
  }
}
```

<img src="assets/icons/terminal-svgrepo-com.svg" width="16" height="16" alt="Icon" /> `ServiceBusConnection__fullyQualifiedNamespace` configures the Service Bus trigger to use namespace-based authentication. Configure the namespace for your own Azure Service Bus resource and authenticate with an identity permitted to receive messages. Other functions may require additional storage, Cosmos DB, Event Grid, or Translator configuration and Azure permissions.


### 🔗 Postman HTTP trigger Collection

Postman collection and environment files are included in the `hellow-world-functions/postman` folder. 

Import them into Postman to test the HTTP trigger functions. Update the environment variables with your own values before sending requests.

---

## 📤 Seed the ledger Service Bus queue

The seeder sends five sample messages to `ledger-entries` by default. Scenarios include successful entries, a duplicate transaction, and malformed or rejected entries that exercise dead-letter handling. It uses `DefaultAzureCredential`; sign in with Azure CLI using `az login` before running it. The signed-in identity needs the **Azure Service Bus Data Sender** role on the namespace or queue. Ensure the `ledger-entries` queue exists and has sessions enabled.

🖊️ `SERVICEBUS_NAMESPACE` is required and must be the fully qualified Service Bus namespace host (for example, `my-namespace.servicebus.windows.net`). 

🖊️ `SERVICEBUS_QUEUE` is optional and defaults to `ledger-entries`. 

Run the following commands from the solution directory (`hellow-world-functions`):

### <img src="assets/icons/terminal-bash-svgrepo-com.svg" width="24" height="24" alt="Icon" /> Bash

```bash
az login
export SERVICEBUS_NAMESPACE="my-namespace.servicebus.windows.net"
export SERVICEBUS_QUEUE="ledger-entries"
dotnet run --project FinTechLedger.Seeder/FinTechLedger.Seeder.csproj
```

### <img src="assets/icons/terminal-cmd-svgrepo-com.svg" width="24" height="24" alt="Icon" /> Command Prompt (CMD)

```cmd
az login
set SERVICEBUS_NAMESPACE=my-namespace.servicebus.windows.net
set SERVICEBUS_QUEUE=ledger-entries
dotnet run --project FinTechLedger.Seeder/FinTechLedger.Seeder.csproj
```

### <img src="assets/icons/powershell-svgrepo-com.svg" width="24" height="24" alt="Icon" /> PowerShell

```powershell
az login
$env:SERVICEBUS_NAMESPACE = "my-namespace.servicebus.windows.net"
$env:SERVICEBUS_QUEUE = "ledger-entries"
dotnet run --project .\FinTechLedger.Seeder\FinTechLedger.Seeder.csproj
```

The environment variables are scoped to the current shell session. Change the sample namespace to your own before running; omit the `SERVICEBUS_QUEUE` assignment to use the default queue name.

---