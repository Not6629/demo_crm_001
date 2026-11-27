# CRM Entity Relationship Diagram

Source of truth: `Data/ApplicationDbContext.cs` and the entity classes in `Models/`.
The diagram below shows the eight EF Core tables (the DbSet/table names), all mapped
columns, keys, and relationships. No C# code was changed.

## Mermaid diagram

```mermaid
erDiagram
    Users {
        INTEGER Id PK "PK, identity"
        TEXT FullName "NOT NULL, max 100"
        TEXT Email "UK, NOT NULL, max 256, unique index"
        TEXT PasswordHash "NOT NULL"
        TEXT Role "NOT NULL, UserRole stored as string, max 20"
        TEXT JobTitle "nullable, max 100"
        decimal MonthlySalesQuota "NOT NULL, decimal(18,2), default 50000"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
    }

    Companies {
        INTEGER Id PK "PK, identity"
        TEXT Name "NOT NULL, max 200"
        TEXT Industry "nullable, max 100"
        TEXT Website "nullable, max 200"
        TEXT Phone "nullable, max 50"
        TEXT Address "nullable, max 500"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
    }

    Contacts {
        INTEGER Id PK "PK, identity"
        TEXT FirstName "NOT NULL, max 100"
        TEXT LastName "NOT NULL, max 100"
        TEXT Email "nullable, max 256"
        TEXT Phone "nullable, max 50"
        TEXT JobTitle "nullable, max 100"
        INTEGER CompanyId FK "nullable, FK to Companies.Id, index, ON DELETE SET NULL"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
    }

    Activities {
        INTEGER Id PK "PK, identity"
        INTEGER Type "NOT NULL, ActivityType stored as int, default Note"
        TEXT Subject "NOT NULL, max 200"
        TEXT Notes "nullable"
        TEXT DueDate "nullable, DateTime"
        INTEGER IsCompleted "NOT NULL, bool"
        INTEGER ContactId FK "NOT NULL, FK to Contacts.Id, index, ON DELETE CASCADE"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
    }

    ProductGroups {
        INTEGER Id PK "PK, identity"
        TEXT GroupCode "UK, NOT NULL, max 50, unique index"
        TEXT Name "NOT NULL, max 100"
    }

    Products {
        INTEGER Id PK "PK, identity"
        TEXT ItemCode "UK, NOT NULL, max 50, unique index"
        TEXT Name "NOT NULL, max 200"
        INTEGER ProductGroupId FK "NOT NULL, FK to ProductGroups.Id, index, ON DELETE RESTRICT"
        decimal DefaultUnitCost "NOT NULL, decimal(18,2)"
        decimal DefaultSalePrice "NOT NULL, decimal(18,2)"
        INTEGER StockQuantity "NOT NULL"
    }

    Deals {
        INTEGER Id PK "PK, identity"
        TEXT PurchaseOrderNumber "NOT NULL, max 50, index"
        TEXT PurchaseDate "NOT NULL, DateTime"
        INTEGER IsStockDeducted "NOT NULL, bool"
        TEXT Title "NOT NULL, max 200"
        decimal Amount "NOT NULL, decimal(18,2)"
        decimal EstimatedCost "NOT NULL, decimal(18,2), default 0"
        INTEGER Stage "NOT NULL, DealStage stored as int, default Lead"
        TEXT ExpectedCloseDate "nullable, DateTime"
        INTEGER CompanyId FK "NOT NULL, FK to Companies.Id, index, ON DELETE CASCADE"
        INTEGER ContactId FK "nullable, FK to Contacts.Id, index, ON DELETE SET NULL"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
    }

    DealItems {
        INTEGER Id PK "PK, identity"
        INTEGER DealId FK "NOT NULL, FK to Deals.Id, index, ON DELETE CASCADE"
        INTEGER ProductId FK "NOT NULL, FK to Products.Id, index, ON DELETE RESTRICT"
        INTEGER Quantity "NOT NULL"
        decimal UnitCost "NOT NULL, decimal(18,2)"
        decimal UnitSalePrice "NOT NULL, decimal(18,2)"
    }

    Companies   |o--o{  Contacts      : "has contacts (link is optional)"
    Companies   ||--o{  Deals         : "has purchase orders"
    Contacts    ||--o{  Activities    : "logs activities"
    Contacts    |o--o{  Deals         : "optional primary contact"
    Deals       ||--o{  DealItems     : "contains line items"
    ProductGroups ||--o{ Products     : "groups catalogue items"
    Products    ||--o{  DealItems     : "referenced by line items"
```

### Cardinality key

- `||` exactly one, `|o` / `o|` zero or one, `|{` / `}|` one or more, `o{` / `}o` zero or more.
- Marker pairs are read from each end of the line. For example,
  `Companies |o--o{ Contacts` means *each contact has zero or one company, and each
  company has zero or more contacts* (because `Contacts.CompanyId` is nullable).
- `PK` = primary key, `FK` = foreign key, `UK` = unique key/index.
- SQLite storage notes: `int` -> `INTEGER`; `bool` and non-string enums -> `INTEGER`;
  `DateTime` -> `TEXT`; `AppUser.Role` is converted to `string` -> `TEXT`;
  decimal properties configured with `HasColumnType("decimal(18,2)")` are shown as
  `decimal` with the precision noted in the comment.

## Table-by-table summary

### Users (`AppUser`)
Local CRM accounts used by cookie authentication. Only the password hash is stored.
- `Id` — `INTEGER` PK, identity.
- `FullName`, `Email`, `PasswordHash` — required; `Email` is unique (unique index, max 256).
- `Role` — required `UserRole` enum (`Admin` / `SalesRep`) converted to a string (max 20).
- `JobTitle` — optional (max 100).
- `MonthlySalesQuota` — required `decimal(18,2)`, default `50000`; used for quota reporting.
- `CreatedAtUtc` — required timestamp.
- No relationships to other tables.

### Companies (`Company`)
Customers or prospect organisations; the parent of contacts and purchase orders.
- `Id` — `INTEGER` PK; `Name` required (max 200).
- `Industry`, `Website`, `Phone`, `Address` — optional (max 100 / 200 / 50 / 500).
- `CreatedAtUtc` — required timestamp.
- 0..many `Contacts` (`ON DELETE SET NULL` — contacts survive company deletion).
- 0..many `Deals` (`ON DELETE CASCADE`).

### Contacts (`Contact`)
People associated with an optional company; parent of activities and optional primary contact on deals.
- `Id` — `INTEGER` PK; `FirstName` and `LastName` required (max 100 each).
- `Email`, `Phone`, `JobTitle` — optional (max 256 / 50 / 100).
- `CompanyId` — nullable `INTEGER` FK -> `Companies.Id` (indexed, `SET NULL`).
- `CreatedAtUtc` — required timestamp.
- 0..many `Activities` (`ON DELETE CASCADE`); may be the primary contact on 0..many `Deals`.

### Activities (`Activity`)
Calls, emails, meetings, or notes logged against a contact.
- `Id` — `INTEGER` PK.
- `Type` — required `ActivityType` enum (`Call`, `Email`, `Meeting`, `Note`), stored as `INTEGER`.
- `Subject` — required (max 200); `Notes` optional; `DueDate` optional timestamp.
- `IsCompleted` — required `bool`.
- `ContactId` — required `INTEGER` FK -> `Contacts.Id` (indexed, `ON DELETE CASCADE`).
- `CreatedAtUtc` — required timestamp.

### ProductGroups (`ProductGroup`)
Catalogue categories such as `GRP-HW`.
- `Id` — `INTEGER` PK.
- `GroupCode` — required, unique (unique index, max 50).
- `Name` — required (max 100).
- 0..many `Products` (`ON DELETE RESTRICT` — a group with products cannot be deleted).

### Products (`Product`)
Warehouse catalogue items that can be sold on purchase orders.
- `Id` — `INTEGER` PK.
- `ItemCode` — required, unique (unique index, max 50, e.g. `PRD-1001`).
- `Name` — required (max 200).
- `ProductGroupId` — required `INTEGER` FK -> `ProductGroups.Id` (indexed, `ON DELETE RESTRICT`).
- `DefaultUnitCost`, `DefaultSalePrice` — required `decimal(18,2)`.
- `StockQuantity` — required `INTEGER`, adjusted when deals are won/lost.
- 0..many `DealItems` (`ON DELETE RESTRICT` — products with sales history are protected).

### Deals (`Deal`)
Purchase-order headers (`PO-yyyy-nnnn`) with financial totals and optional primary contact.
- `Id` — `INTEGER` PK.
- `PurchaseOrderNumber` — required (max 50, indexed, not unique).
- `PurchaseDate` — required timestamp; `ExpectedCloseDate` optional.
- `IsStockDeducted` — required `bool` flag for the stock deduction rule.
- `Title` — required (max 200).
- `Amount` — required `decimal(18,2)`; `EstimatedCost` — required `decimal(18,2)`, default `0`.
- `Stage` — required `DealStage` enum, stored as `INTEGER`.
- `CompanyId` — required `INTEGER` FK -> `Companies.Id` (indexed, `ON DELETE CASCADE`).
- `ContactId` — nullable `INTEGER` FK -> `Contacts.Id` (indexed, `ON DELETE SET NULL`).
- `CreatedAtUtc` — required timestamp.
- 0..many `DealItems` (`ON DELETE CASCADE`).
- **Not mapped/omitted:** `GrossProfit` and `MarginPercentage` are `[NotMapped]`;
  their values are derived in memory from `Amount` and `EstimatedCost`.

### DealItems (`DealItem`)
Price/quantity snapshots for one product on one purchase order.
- `Id` — `INTEGER` PK.
- `DealId` — required `INTEGER` FK -> `Deals.Id` (indexed, `ON DELETE CASCADE`).
- `ProductId` — required `INTEGER` FK -> `Products.Id` (indexed, `ON DELETE RESTRICT`).
- `Quantity` — required `INTEGER`.
- `UnitCost`, `UnitSalePrice` — required `decimal(18,2)` (negotiated per deal).
- **Not mapped/omitted:** `TotalCost` and `TotalSalePrice` are `[NotMapped]` computed values.
