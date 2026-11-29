# CRM Entity Relationship Diagram

Source of truth: `Data/ApplicationDbContext.cs` and the entity classes in `Models/`.
The diagram below shows the nine EF Core tables (the DbSet/table names), all mapped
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
        TEXT TaxId "nullable, max 50"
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
        INTEGER FilterLifespanMonths "nullable, int"
        INTEGER ReplacementProductId FK "nullable, FK to Products.Id, index, ON DELETE RESTRICT"
        TEXT Description "nullable, max 2000"
        TEXT ImageUrl "nullable, max 500"
        TEXT GalleryImagesJson "nullable, max 2000"
        INTEGER IsStorefrontVisible "NOT NULL, bool, default true, index"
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
        TEXT Notes "nullable, max 1000"
        INTEGER CompanyId FK "NOT NULL, FK to Companies.Id, index, ON DELETE CASCADE"
        INTEGER ContactId FK "nullable, FK to Contacts.Id, index, ON DELETE SET NULL"
        TEXT CreatedAtUtc "NOT NULL, DateTime"
        TEXT UpdatedAtUtc "NOT NULL, DateTime, indexed with Stage"
    }

    DealItems {
        INTEGER Id PK "PK, identity"
        INTEGER DealId FK "NOT NULL, FK to Deals.Id, index, ON DELETE CASCADE"
        INTEGER ProductId FK "NOT NULL, FK to Products.Id, index, ON DELETE RESTRICT"
        INTEGER Quantity "NOT NULL"
        decimal UnitCost "NOT NULL, decimal(18,2)"
        decimal UnitSalePrice "NOT NULL, decimal(18,2)"
    }

    CustomerFilterAssets {
        INTEGER Id PK "PK, identity"
        INTEGER CompanyId FK "NOT NULL, FK to Companies.Id, index, ON DELETE CASCADE"
        INTEGER ContactId FK "nullable, FK to Contacts.Id, ON DELETE SET NULL"
        INTEGER DeviceProductId FK "NOT NULL, FK to Products.Id, ON DELETE RESTRICT"
        INTEGER ReplacementProductId FK "NOT NULL, FK to Products.Id, ON DELETE RESTRICT"
        TEXT InstalledDate "NOT NULL, DateTime"
        TEXT LastFilterChangedDate "NOT NULL, DateTime"
        TEXT NextFilterDueDate "NOT NULL, DateTime, index"
        INTEGER IsActive "NOT NULL, bool, default true"
    }

    Companies         |o--o{  Contacts             : "has contacts (link is optional)"
    Companies         ||--o{  Deals                : "has purchase orders"
    Companies         ||--o{  CustomerFilterAssets : "owns installed filter assets"
    Contacts          ||--o{  Activities           : "logs activities"
    Contacts          |o--o{  Deals                : "optional primary contact"
    Contacts          |o--o{  CustomerFilterAssets : "optional asset contact"
    Deals             ||--o{  DealItems            : "contains line items"
    ProductGroups     ||--o{  Products             : "groups catalogue items"
    Products          ||--o{  DealItems            : "referenced by line items"
    Products          |o--o{  Products             : "replacement cartridge"
    Products          ||--o{  CustomerFilterAssets : "installed device"
    Products          ||--o{  CustomerFilterAssets : "replacement cartridge"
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
Customers or prospect organisations; the parent of contacts, purchase orders, and installed filter assets.
- `Id` — `INTEGER` PK; `Name` required (max 200).
- `Industry`, `Website`, `Phone`, `Address`, `TaxId` — optional (max 100 / 200 / 50 / 500 / 50). `TaxId` is collected on B2B storefront quotes.
- `CreatedAtUtc` — required timestamp.
- 0..many `Contacts` (`ON DELETE SET NULL` — contacts survive company deletion).
- 0..many `Deals` (`ON DELETE CASCADE`).
- 0..many `CustomerFilterAssets` (`ON DELETE CASCADE`).

### Contacts (`Contact`)
People associated with an optional company; parent of activities and optional primary contact on deals/assets.
- `Id` — `INTEGER` PK; `FirstName` and `LastName` required (max 100 each).
- `Email`, `Phone`, `JobTitle` — optional (max 256 / 50 / 100).
- `CompanyId` — nullable `INTEGER` FK -> `Companies.Id` (indexed, `SET NULL`).
- `CreatedAtUtc` — required timestamp.
- 0..many `Activities` (`ON DELETE CASCADE`); may be the primary contact on 0..many `Deals` and 0..many `CustomerFilterAssets`.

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
Warehouse catalogue items that can be sold on purchase orders, displayed in the public storefront, and tracked as filtration devices/cartridges.
- `Id` — `INTEGER` PK.
- `ItemCode` — required, unique (unique index, max 50, e.g. `PRD-1001`).
- `Name` — required (max 200).
- `ProductGroupId` — required `INTEGER` FK -> `ProductGroups.Id` (indexed, `ON DELETE RESTRICT`).
- `DefaultUnitCost`, `DefaultSalePrice` — required `decimal(18,2)`.
- `StockQuantity` — required `INTEGER`, adjusted when deals are won/lost or restored.
- `FilterLifespanMonths` — nullable `INTEGER`; months before a filter cartridge needs replacement (e.g. 6 or 12).
- `ReplacementProductId` — nullable `INTEGER` FK -> `Products.Id` (indexed, `ON DELETE RESTRICT`); points a filtration device at its matching replacement cartridge.
- `Description` — optional storefront description (max 2000).
- `ImageUrl` — optional primary storefront image URL (max 500).
- `GalleryImagesJson` — optional JSON array of additional gallery image URLs (max 2000).
- `IsStorefrontVisible` — required `bool`, default `true` (indexed); controls public storefront visibility.
- 0..many `DealItems` (`ON DELETE RESTRICT` — products with sales history are protected).
- 0..many `CustomerFilterAssets` as installed device (`DeviceProductId`, `ON DELETE RESTRICT`).
- 0..many `CustomerFilterAssets` as replacement cartridge (`ReplacementProductId`, `ON DELETE RESTRICT`).
- Optional self-reference to replacement cartridge product (`ReplacementProductId`).

### Deals (`Deal`)
Purchase-order headers (`PO-yyyy-nnnn`, `WEB-...`, or `B2B-...`) with financial totals, optional primary contact, and storefront/CRM lifecycle metadata.
- `Id` — `INTEGER` PK.
- `PurchaseOrderNumber` — required (max 50, indexed, not unique).
- `PurchaseDate` — required timestamp; `ExpectedCloseDate` optional.
- `IsStockDeducted` — required `bool` flag for the stock deduction rule.
- `Title` — required (max 200).
- `Amount` — required `decimal(18,2)`; `EstimatedCost` — required `decimal(18,2)`, default `0`.
- `Stage` — required `DealStage` enum (`Lead`, `Qualified`, `Proposal`, `Negotiation`, `ClosedWon`, `ClosedLost`), stored as `INTEGER`.
- `Notes` — optional (max 1000); captures storefront shipping details, customer notes, and promotions.
- `CompanyId` — required `INTEGER` FK -> `Companies.Id` (indexed, `ON DELETE CASCADE`).
- `ContactId` — nullable `INTEGER` FK -> `Contacts.Id` (indexed, `ON DELETE SET NULL`).
- `CreatedAtUtc` — required timestamp.
- `UpdatedAtUtc` — required timestamp; updated when deal header, stage, or line items change. Used for stale-deal detection. Indexed together with `Stage`.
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

### CustomerFilterAssets (`CustomerFilterAsset`)
Installed filtration systems at customer sites and the lifecycle of their replaceable filter cartridges.
- `Id` — `INTEGER` PK.
- `CompanyId` — required `INTEGER` FK -> `Companies.Id` (indexed, `ON DELETE CASCADE`).
- `ContactId` — nullable `INTEGER` FK -> `Contacts.Id` (`ON DELETE SET NULL`).
- `DeviceProductId` — required `INTEGER` FK -> `Products.Id` (`ON DELETE RESTRICT`); the installed filtration device.
- `ReplacementProductId` — required `INTEGER` FK -> `Products.Id` (`ON DELETE RESTRICT`); the cartridge that fits the device.
- `InstalledDate` — required timestamp.
- `LastFilterChangedDate` — required timestamp.
- `NextFilterDueDate` — required timestamp (indexed); used for filter renewal due alerts.
- `IsActive` — required `bool`, default `true`.
- **Behavioral notes (from domain rules):** created/updated when `ClosedWon` deals include filtration devices or replacement cartridges. Assets with `NextFilterDueDate <= DateTime.UtcNow.AddDays(30)` surface renewal-due alerts and support "Create Renewal Deal" actions.
