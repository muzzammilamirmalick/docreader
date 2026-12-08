# Deploy plan: Azure App Service and Azure SQL

One App Service runs the API and serves the built React app from the same address. Data lives in Azure SQL. Nothing here has been run yet.

## What you need

- An Azure subscription and the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli), signed in with `az login`.
- An Anthropic API key.

## 1. Choose names

Pick your own values. The app name becomes `https://<app>.azurewebsites.net`, so it must be globally unique.

```bash
RG=docreader-rg
LOCATION=canadacentral
SQL_SERVER=docreader-sql-<yourname>
SQL_DB=docreader
SQL_ADMIN=docreaderadmin
PLAN=docreader-plan
APP=docreader-<yourname>
```

## 2. Create the resource group and database

```bash
az group create --name $RG --location $LOCATION

# Type a strong password. It is not shown on screen and is never saved to the repo.
read -s SQL_PASSWORD

az sql server create --name $SQL_SERVER --resource-group $RG --location $LOCATION \
  --admin-user $SQL_ADMIN --admin-password "$SQL_PASSWORD"

# Basic tier is enough for a demo.
az sql db create --name $SQL_DB --server $SQL_SERVER --resource-group $RG --service-objective Basic

# Lets Azure services (the App Service) reach the database.
az sql server firewall-rule create --server $SQL_SERVER --resource-group $RG \
  --name AllowAzureServices --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
```

## 3. Create the App Service

```bash
az appservice plan create --name $PLAN --resource-group $RG --location $LOCATION --sku B1 --is-linux

az webapp create --name $APP --resource-group $RG --plan $PLAN --runtime "DOTNETCORE:10.0"

# HTTPS only, modern TLS.
az webapp update --name $APP --resource-group $RG --https-only true
az webapp config set --name $APP --resource-group $RG --min-tls-version 1.2 --ftps-state Disabled

# Always On keeps the app awake so the nightly demo reset runs, and the first visitor does not wait for a cold start.
az webapp config set --name $APP --resource-group $RG --always-on true
```

## 4. Add settings (secrets live here, not in the repo)

```bash
CONN="Server=tcp:$SQL_SERVER.database.windows.net,1433;Database=$SQL_DB;User ID=$SQL_ADMIN;Password=$SQL_PASSWORD;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

az webapp config connection-string set --name $APP --resource-group $RG \
  --connection-string-type SQLAzure --settings Default="$CONN"

read -s ANTHROPIC_KEY

az webapp config appsettings set --name $APP --resource-group $RG --settings \
  ASPNETCORE_ENVIRONMENT=Production \
  Database__Provider=SqlServer \
  Anthropic__ApiKey="$ANTHROPIC_KEY" \
  Anthropic__Model=claude-opus-5-5   Demo__Enabled=true   AiBudget__DemoReadsPerHour=10   AiBudget__MaxReadsPerHour=40
```

Double underscores (`__`) map to `:` in .NET configuration, so `Anthropic__ApiKey` becomes `Anthropic:ApiKey`.

## 5. Build and deploy

From the repo root:

```bash
cd web && npm ci && npm run build && cd ..      # writes the React app into api/DocReader.Api/wwwroot
dotnet publish api/DocReader.Api -c Release -o publish
cd publish && zip -r ../app.zip . && cd ..   # on Windows PowerShell: Compress-Archive publish\* app.zip
az webapp deploy --name $APP --resource-group $RG --src-path app.zip --type zip
```

On first start the app creates its tables in Azure SQL.

## 6. Check it

1. Open `https://<app>.azurewebsites.net` and click **Try the demo**. The history should show seven sample documents.
2. On the Upload page, click a sample. It should open right away with a duplicate flag, without calling the model.
3. Upload a document of your own to confirm the model call works with your key.
4. In the portal, open **Log stream** and confirm you see "Processed document" lines and no document text.

## Costs and clean up

A B1 plan and a Basic database cost a small monthly amount; check the [pricing calculator](https://azure.microsoft.com/pricing/calculator/) for current numbers. Model calls are billed by Anthropic per token, and the hourly AI budget caps how many can happen. It is also worth setting a monthly spend limit in the Anthropic console as a second safety net.

To remove everything:

```bash
az group delete --name $RG
```

## Before real production use

- Store the API key and SQL password in **Key Vault** and use Key Vault references in app settings.
- Connect to SQL with a **managed identity** instead of a password.
- Switch from `EnsureCreated` to **EF Core migrations**.
- Add a **deploy job** to GitHub Actions using OpenID Connect, so no Azure secrets are stored in GitHub.
