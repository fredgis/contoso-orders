# Contoso Orders Web Portal (v2.4)

> **Internal Application Documentation** · Contoso IT Operations · Release 2.4 (October 2014)
> **Owner:** Contoso Commercial IT Team · **Environment:** On-Premises Production (`CONTOSO-SQL14`)

Internal order entry and customer order-history portal used by Contoso sales staff. Runs on a single on-premises Windows server hosting both **Internet Information Services (IIS)** and **Microsoft SQL Server 2014 Express**.

---

## System Architecture (On-Premises, Single Server)

```mermaid
flowchart LR
  User["Sales Staff Browser<br>(Corporate LAN · HTTP :80)"] --> IIS["IIS Web Server<br>ContosoOrders AppPool<br>ASP.NET MVC 5 / .NET Framework"]
  IIS -->|"ADO.NET (System.Data.SqlClient)<br>SQL Login: contoso_app (Web.config)"| SQL["SQL Server 2014 Express<br>Instance: MSSQLSERVER (TCP 1433)"]
  subgraph Host["Server CONTOSO-SQL14 (10.10.1.10 · Private LAN)"]
    IIS
    SQL --> DB1[("ContosoOrders<br>Customers, Products,<br>Orders, OrderLines<br>dbo.usp_CreateOrder<br>dbo.vCustomerHistory")]
    SQL --> DB2[("ContosoArchive<br>ArchivedOrders<br>(2011-2013 History)")]
    DB1 -. "Cross-database three-part query<br>ContosoArchive.dbo.ArchivedOrders" .-> DB2
  end
```

```text
+-----------------------------------------------------------------------------+
|  CONTOSO-SQL14 (10.10.1.10 - Windows Server, Private Datacenter LAN)        |
|                                                                             |
|   [ Sales Browser ] --HTTP :80--> [ IIS: ContosoOrders (ASP.NET MVC 5) ]    |
|                                               |                             |
|                        System.Data.SqlClient  |  Web.config (SQL Login)     |
|                                               v                             |
|                  [ SQL Server 2014 SP3 Express (MSSQLSERVER :1433) ]        |
|                          |                                  |               |
|                          v                                  v               |
|             +------------------------+         +-------------------------+  |
|             |     ContosoOrders      |  VIEW   |     ContosoArchive      |  |
|             |  - dbo.Customers       | ------> |  - dbo.ArchivedOrders   |  |
|             |  - dbo.Products        | 3-part  |    (historical orders)  |  |
|             |  - dbo.Orders          |  name   +-------------------------+  |
|             |  - dbo.OrderLines      |                                      |
|             |  - dbo.usp_CreateOrder |                                      |
|             +------------------------+                                      |
+-----------------------------------------------------------------------------+
```

---

## Technical Stack

| Component | Version / Configuration | Notes |
|---|---|---|
| **Web Framework** | ASP.NET MVC 5 (C#, Razor views) | Classic `.NET Framework` web application (`Web.config` + `Global.asax`) |
| **Data Access** | ADO.NET (`System.Data.SqlClient`) | Direct SQL queries and stored procedure calls in `App_Code\OrdersRepository.cs` |
| **Database Engine** | Microsoft SQL Server 2014 SP3 Express (64-bit) | Default instance `MSSQLSERVER`, TCP `1433`, Mixed Mode authentication, `SIMPLE` recovery |
| **Databases** | `ContosoOrders` + `ContosoArchive` | Compatibility level `120` (SQL Server 2014); linked via cross-database view `dbo.vCustomerHistory` |
| **Web Hosting** | IIS (`ContosoOrders` site, HTTP port 80) | Co-located on the database host `CONTOSO-SQL14` |
| **Authentication** | SQL Server Login (`contoso_app`) | Connection string configured in `ContosoOrders\Web.config` (password applied at deployment) |

---

## Application Endpoints

| Route | Method | Description |
|---|---|---|
| `/` | `GET` | Executive KPIs, latest orders list, and quick New Order form |
| `/Home/CreateOrder` | `POST` | Submits a new order via `dbo.usp_CreateOrder` (anti-forgery protected) |
| `/Home/History/{id}` | `GET` | Full customer history combining active (`ContosoOrders`) and historical (`ContosoArchive`) orders through `dbo.vCustomerHistory` |
| `/Home/Health` | `GET` | Diagnostic JSON endpoint returning web host name, SQL Server instance, and engine version |

---

## Database Objects & Cross-Database Dependency

The `ContosoOrders` database depends directly on `ContosoArchive` on the same SQL Server instance:

- **`dbo.vCustomerHistory`** (`ContosoOrders`): unions `ContosoOrders.dbo.Orders` with `ContosoArchive.dbo.ArchivedOrders` using a **three-part object name** (`ContosoArchive.dbo.ArchivedOrders`).
- **`dbo.usp_CreateOrder`** (`ContosoOrders`): inserts an order header and line item transactionally inside `ContosoOrders`.
- Both databases must remain co-located on the same SQL Server instance (or the view must be refactored) for `/Home/History/{id}` to function.

---

## Local Build & IIS Deployment

### Prerequisites

- Windows with Visual Studio 2013+ / Build Tools (`MSBuild` + `.NET Framework 4.7.2` Targeting Pack)
- Local or accessible SQL Server 2014 instance with `ContosoOrders` and `ContosoArchive` databases

### Build Command

```powershell
msbuild ContosoOrders.sln /restore /p:Configuration=Release
```

### IIS Deployment Checklist (2014 Standard Runbook)

1. Publish Release output to `C:\inetpub\ContosoOrders` on `CONTOSO-SQL14`.
2. Verify the `ContosoOrders` connection string in `Web.config` points to `Server=localhost;Database=ContosoOrders;User Id=contoso_app;Password=<secret>;`.
3. Recycle the `ContosoOrders` IIS Application Pool and verify `http://localhost/Home/Health` returns `"status": "ok"`.

---

## Operational Notes & Known Technical Debt

- **Single point of failure:** IIS and SQL Server share a single host (`CONTOSO-SQL14`) with no high availability or automated offsite backup schedule.
- **Plaintext database credentials:** The application connects with a static SQL login (`contoso_app`) stored in `Web.config`.
- **SQL Server 2014 lifecycle:** SQL Server 2014 Express reached End of Extended Support in July 2024 (no further security updates).
- **Tight database coupling:** `dbo.vCustomerHistory` requires cross-database three-part queries between `ContosoOrders` and `ContosoArchive`.
