# Phase 1 database notes

- WhatsApp entities are removed from the application DbContext.
- The historical EF Core migrations are intentionally retained. They are part of the migration history and later migration snapshots include the model state at their respective points in time. Deleting or rewriting them blindly can break upgrades for databases that already applied them.
- `DatabaseScripts/RemoveWhatsAppTables.sql` removes only the two WhatsApp tables. Back up the database first and run this script only after confirming the application no longer uses those tables.
- A new clean baseline migration must be generated with the same EF Core/.NET SDK version used by the project after the updated source is opened locally. Do not delete `__EFMigrationsHistory` or reset the database as a shortcut.

## Generate the EF Core removal migration (run from the solution folder)

After installing/restoring the project's .NET SDK and EF Core tools, run:

```powershell
dotnet ef migrations add RemoveWhatsAppFeature --project BorewellService.DAL --startup-project BorewellService.API
```

Inspect the generated migration. It should drop only `WhatsAppLinkVerifications` and `WhatsAppCustomerLinks` (if they exist in the current model/database history). Then apply it only after taking a SQL Server backup:

```powershell
dotnet ef database update --project BorewellService.DAL --startup-project BorewellService.API
```

Do not run both the generated migration and `RemoveWhatsAppTables.sql` against the same database; they perform the same cleanup.
