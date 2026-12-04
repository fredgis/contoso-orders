# Modernization Plan: Migrate Contoso Orders to Azure App Service with Azure SQL Managed Instance

**Project**: ContosoOrders

---

## Technical Framework

- **Language**: C#
- **Framework**: ASP.NET MVC 5 on .NET Framework 4.7.2 (no runtime upgrade in this plan)
- **Build Tool**: MSBuild
- **Database**: SQL Server (local SQL login), with a cross-database customer history view that
  reads a separate `ContosoArchive` database
- **Key Dependencies**: System.Data.SqlClient, ASP.NET MVC 5, System.Web.Mvc

---

## Overview

> This migration moves Contoso Orders from an on-premises-style deployment to Azure App Service
> (Windows), keeping the existing ASP.NET MVC 5 / .NET Framework 4.7.2 codebase unchanged in
> runtime terms. The database moves to Azure SQL Managed Instance rather than Azure SQL Database,
> because the customer history view performs a cross-database query against `ContosoArchive`,
> which Managed Instance supports and single Azure SQL Database does not. The new architecture
> will:
>
> - Remove the standing SQL login and its password from `Web.config`, so no database secret ever
>   lives in the repository or in configuration files.
> - Authenticate to SQL Managed Instance using the App Service system-assigned managed identity
>   through Microsoft Entra-only authentication, removing a long-lived credential as an attack
>   surface.
> - Continue to serve the existing pages and the `/Home/Health` JSON endpoint unchanged, with the
>   `ContosoOrders` connection string supplied by App Service at runtime instead of being
>   committed to source control.
>
> The migration assumes the target Azure resources (App Service and SQL Managed Instance) already
> exist and does not provision or modify any infrastructure.

---

## Migration Impact Summary

| Application   | Original Service      | New Azure Service            | Authentication                     | Comments                                                          |
|---------------|------------------------|-------------------------------|-------------------------------------|--------------------------------------------------------------------|
| ContosoOrders | On-prem/IIS hosting    | Azure App Service (Windows)   | N/A (App Service hosting)           | ASP.NET MVC 5 / .NET Framework 4.7.2 kept as-is, no runtime upgrade |
| ContosoOrders | SQL Server (SQL login) | Azure SQL Managed Instance    | App Service system-assigned MI (Entra-only) | Chosen over Azure SQL Database due to cross-database query to `ContosoArchive` |

---

## Open Questions & Questionnaire

- [x] Q: Should the plan include environment/infrastructure provisioning? → A: No — the Azure App
      Service and SQL Managed Instance resources already exist; this plan must not create or
      change infrastructure.
- [x] Q: Should the plan include a .NET runtime upgrade? → A: No — ASP.NET MVC 5 on .NET
      Framework 4.7.2 is kept as-is.
- [x] Q: Should the plan include a security/CVE remediation task? → A: Yes (default) — included
      after the database migration task.
- [x] Q: Which Azure deployment target should the plan use? → A: Azure App Service (Windows),
      using the existing resource.
- [ ] Integration testing was not requested and no provisioned test environment or resource
      details (resource ID / subscription + resource group) were supplied, so no integration test
      task was added. Revisit if real-mode integration testing against the existing SQL Managed
      Instance / App Service becomes needed.
