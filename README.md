<h1 align="center">Contoso Orders</h1>

<p align="center">
  <img src="https://img.shields.io/badge/Hosting-Azure%20App%20Service-0f6cbd?style=flat-square&logo=microsoftazure&logoColor=white" alt="Azure App Service">
  <img src="https://img.shields.io/badge/Database-Azure%20SQL%20Managed%20Instance-0078d4?style=flat-square&logo=microsoftazure&logoColor=white" alt="Azure SQL Managed Instance">
  <img src="https://img.shields.io/badge/Auth-Microsoft%20Entra%20Managed%20Identity-107c10?style=flat-square" alt="Entra Managed Identity">
  <img src="https://img.shields.io/badge/Driver-Microsoft.Data.SqlClient%206.0.2-5c2d91?style=flat-square" alt="Microsoft.Data.SqlClient 6.0.2">
  <img src="https://img.shields.io/badge/Vulnerabilities-0%20CVEs-0e700e?style=flat-square" alt="0 CVEs">
</p>

<p align="center">
  Internal order-management web application for Contoso Ltd, modernized from on-premises IIS and SQL Server 2014 Express to passwordless Azure PaaS.
</p>

---

## Target architecture on Azure

Every database connection runs over a private Azure virtual network using Microsoft Entra Managed Identity. No SQL login, password, or storage key remains in code or configuration.

```mermaid
flowchart LR
  User(["<b>Contoso user</b><br/>Browser over HTTPS"]):::user
  Entra["<b>Microsoft Entra ID</b><br/>App Service Easy Auth<br/>Managed Identity tokens"]:::entra

  subgraph Azure["Azure · Sweden Central (Private VNet)"]
    direction LR
    subgraph WebSub["App Service subnet (VNet integration)"]
      App["<b>Azure App Service (Windows)</b><br/>ASP.NET MVC 5 · .NET 4.7.2<br/>Microsoft.Data.SqlClient 6.0.2<br/>System-Assigned Managed Identity"]:::webapp
    end

    subgraph MiSub["SQL Managed Instance subnet (private only)"]
      subgraph SQLMI["Azure SQL Managed Instance · Entra-only"]
        direction TB
        Orders[("<b>ContosoOrders</b><br/>Customers · Products<br/>Orders · OrderLines<br/><i>dbo.vCustomerHistory</i>")]:::dbPrimary
        Archive[("<b>ContosoArchive</b><br/>ArchivedOrders<br/><i>Read-only</i>")]:::dbArchive
        Orders -. "3-part cross-DB join" .-> Archive
      end
    end
  end

  User -->|"1. HTTPS sign-in"| Entra
  Entra -->|"2. Verified identity<br/>(NameIdentifier claim)"| App
  App -->|"3. Request SQL token"| Entra
  App ==>|"4. Private TCP 1433<br/>Active Directory Managed Identity"| Orders

  classDef user fill:#f1f5f9,stroke:#475569,stroke-width:2px,color:#0f172a
  classDef entra fill:#5c2d91,stroke:#3b1a63,stroke-width:2px,color:#ffffff
  classDef webapp fill:#0f6cbd,stroke:#08427a,stroke-width:2px,color:#ffffff
  classDef dbPrimary fill:#0e700e,stroke:#094d09,stroke-width:2px,color:#ffffff
  classDef dbArchive fill:#037579,stroke:#024f52,stroke-width:2px,color:#ffffff

  style Azure fill:#f0f7ff,stroke:#0f6cbd,stroke-width:2px,color:#08427a
  style WebSub fill:#e6f2fc,stroke:#6cb0eb,stroke-width:1.5px,stroke-dasharray:5 4,color:#0b4f8a
  style MiSub fill:#e6f6ee,stroke:#5cb88a,stroke-width:1.5px,stroke-dasharray:5 4,color:#0b5d2b
  style SQLMI fill:#ffffff,stroke:#0078d4,stroke-width:2px,color:#004e8c

  linkStyle 0,1,2 stroke:#5c2d91,stroke-width:2px
  linkStyle 3 stroke:#0e700e,stroke-width:3px
  linkStyle 4 stroke:#037579,stroke-width:2px,stroke-dasharray:5 4
```

### Passwordless request flow

```mermaid
sequenceDiagram
  autonumber
  actor U as Contoso user
  participant E as Microsoft Entra ID
  participant A as Azure App Service (MI)
  participant M as Azure SQL Managed Instance

  U->>A: GET / or POST /Home/Create
  A->>E: Easy Auth validates tenant session
  E-->>A: User claims (ClaimTypes.NameIdentifier)
  Note over A: Global.cs binds AntiForgeryConfig to NameIdentifier
  A->>E: Request access token for database.windows.net
  E-->>A: Short-lived Entra JWT (no password)
  A->>M: Private TCP 1433 query (ContosoOrders + dbo.vCustomerHistory)
  M-->>A: Orders + ArchivedOrders rows
  A-->>U: Rendered page (App Service + Azure SQL MI)
```

---

## What changed from 2014

Modernized from tag `legacy-2014` (`CONTOSO-SQL14`, SQL Server 2014 SP3 Express) using Azure Catalyst, GitHub Copilot Modernize CLI, and the Microsoft SQL migration skills:

| Area | Before (`legacy-2014`) | After (`modernize/to-azure`) |
|---|---|---|
| Database engine | SQL Server 2014 SP3 Express (out of support since July 2024) | Azure SQL Managed Instance (General Purpose, Entra-only, private VNet) |
| Web hosting | Single Windows Server 2019 VM with IIS 10 | Azure App Service (Windows) with VNet integration and Entra Easy Auth |
| SQL driver | Legacy `System.Data.SqlClient` (31 code occurrences) | `Microsoft.Data.SqlClient` `6.0.2` with `Azure.Identity` |
| Credentials | Plaintext SQL login and password in `Web.config` | System-Assigned Managed Identity (`Authentication=Active Directory Managed Identity`) |
| Security advisories | 2 CVEs in `System.Security.Cryptography.Pkcs` `8.0.1` (`CVE-2026-84008`, `CVE-2026-70162`) | Upgraded to `8.0.2` (0 open CVEs across all 41 NuGet packages) |
| Cross-database view | `dbo.vCustomerHistory` three-part join across `ContosoOrders` and `ContosoArchive` | Preserved unchanged on Azure SQL Managed Instance |
| Anti-forgery under Easy Auth | Default MVC claim check (`identityprovider`, absent in Entra Easy Auth) | `AntiForgeryConfig.UniqueClaimTypeIdentifier = ClaimTypes.NameIdentifier` in `Global.cs` |

---

## Security and identity

App Service authenticates to SQL Managed Instance with its system-assigned managed identity (`Authentication=Active Directory Managed Identity`), so `Web.config` holds no username or password and App Service supplies the runtime connection string through its configuration store. Least-privilege database permissions grant `db_datareader`, `db_datawriter`, and `EXECUTE` on `ContosoOrders`, and `db_datareader` only on `ContosoArchive`. End users reach the site over HTTPS behind Microsoft Entra Easy Auth, while all database traffic stays on private Azure virtual networks.

---

## Application routes

| Route | Purpose |
|---|---|
| `/` | Dashboard KPIs, latest orders, and new order creation form |
| `/Home/History/{id}` | Full customer order history joining live orders and archived orders through `dbo.vCustomerHistory` |
| `/Home/Health` | JSON health probe returning active web host, SQL engine version, and database status |

---

## Databases

| Database | Tables and views | Access granted to App Service MI |
|---|---|---|
| `ContosoOrders` | `dbo.Customers`, `dbo.Products`, `dbo.Orders`, `dbo.OrderLines`, view `dbo.vCustomerHistory` | Read, write, execute |
| `ContosoArchive` | `dbo.ArchivedOrders` | Read only |

The cross-database view `dbo.vCustomerHistory` queries `ContosoArchive.dbo.ArchivedOrders` by three-part name, which is why the workload targets Azure SQL Managed Instance rather than Azure SQL Database.

---

## Build and deploy

Requires Visual Studio Build Tools with MSBuild and the .NET Framework 4.7.2 targeting pack:

```powershell
msbuild ContosoOrders.sln /restore /p:Configuration=Release
```

In production, deployment runs via zip deploy over Kudu with a Microsoft Entra token (basic publishing credentials disabled), and App Service injects the `ContosoOrders` connection string:

```text
Server=tcp:<sqlmi-fqdn>,1433;Initial Catalog=ContosoOrders;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;
```