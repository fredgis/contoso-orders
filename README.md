# Contoso Orders Web Portal (v2.4)

> **Internal Application Documentation** · Contoso Commercial IT · Release 2.4 (October 2014)
> **Host:** `CONTOSO-SQL14` (`10.10.1.10`) · **Environment:** On-Premises Production (Private LAN)

Internal order entry and customer history portal used by Contoso sales staff. Runs on a single on-premises Windows server hosting both Internet Information Services (IIS) and Microsoft SQL Server 2014 Express.

---

## System architecture

![Contoso Orders v2.4 On-Premises System Architecture (Visio diagram)](docs/architecture-2014.svg)

---

## Technical stack

| Component | Configuration | Notes |
|---|---|---|
| Web framework | ASP.NET MVC 5 (C#, Razor) | Classic `.NET Framework` web app (`Web.config` + `Global.asax`) |
| Data access | ADO.NET (`System.Data.SqlClient`) | Queries and stored procedure calls in `App_Code\OrdersRepository.cs` |
| Database engine | SQL Server 2014 SP3 Express (64-bit) | Instance `MSSQLSERVER`, TCP `1433`, Mixed Mode auth, `SIMPLE` recovery |
| Databases | `ContosoOrders` + `ContosoArchive` | Compatibility level `120`; linked by cross-database view `dbo.vCustomerHistory` |
| Web hosting | IIS (`ContosoOrders`, HTTP :80) | Co-located on `CONTOSO-SQL14` |
| Authentication | SQL login (`contoso_app`) | Connection string configured in `ContosoOrders\Web.config` |

---

## Application endpoints

| Route | Method | Description |
|---|---|---|
| `/` | `GET` | Order KPIs, latest orders table, and new order entry form |
| `/Home/CreateOrder` | `POST` | Inserts a new order via `dbo.usp_CreateOrder` (anti-forgery protected) |
| `/Home/History/{id}` | `GET` | Full customer history combining active (`ContosoOrders`) and archived (`ContosoArchive`) orders via `dbo.vCustomerHistory` |
| `/Home/Health` | `GET` | JSON diagnostic probe returning web host name, SQL Server instance, and engine version |

---

## Cross-database dependency

`ContosoOrders` depends directly on `ContosoArchive` on the same SQL Server instance. The view `dbo.vCustomerHistory` unions `ContosoOrders.dbo.Orders` with `ContosoArchive.dbo.ArchivedOrders` via a three-part name, while `dbo.usp_CreateOrder` creates an order header and line item transactionally inside `ContosoOrders`. Both databases must stay on the same SQL Server instance unless the view is rewritten.

---

## Build and IIS deployment

Requires Windows with Visual Studio / MSBuild (`.NET Framework 4.7.2` targeting pack) and SQL Server 2014 with both databases present:

```powershell
msbuild ContosoOrders.sln /restore /p:Configuration=Release
```

Standard deployment to `CONTOSO-SQL14`:

1. Publish Release output to `C:\inetpub\ContosoOrders`.
2. Verify the `ContosoOrders` connection string in `Web.config` (`Server=localhost;Database=ContosoOrders;User Id=contoso_app;Password=<secret>;`).
3. Recycle the `ContosoOrders` IIS Application Pool and verify `http://localhost/Home/Health` returns `"status": "ok"`.

---

## Known operational constraints

IIS and SQL Server share a single host (`CONTOSO-SQL14`) with no high availability and no offsite backup schedule. The website authenticates using a static SQL login stored in `Web.config`. SQL Server 2014 Express left extended support in July 2024 and no longer receives security patches.