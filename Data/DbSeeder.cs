#nullable enable

using DemoCrm.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DemoCrm.Data;

/// <summary>
/// Populates the CRM with a deterministic water-filtration catalogue and a
/// twenty-customer lifecycle story (installations, cartridge replacements,
/// upcoming renewals and a couple of stale open deals).
/// </summary>
public static class DbSeeder
{
    private static readonly (string GroupCode, string Name)[] SeedProductGroups =
    [
        ("GRP-SYS", "Water Filtration Systems"),
        ("GRP-FLT", "Replacement Filter Cartridges")
    ];

    // item code, name, group, cost, price, filter lifespan, matching cartridge, stock
    private static readonly (
        string ItemCode,
        string Name,
        string GroupCode,
        decimal Cost,
        decimal Price,
        int? Lifespan,
        string? ReplacementCode,
        int Stock)[] SeedProducts =
    [
        ("SYS-RO400", "AquaPure Compact Under-Sink RO", "GRP-SYS", 140m, 290m, 6, "FLT-RO400", 40),
        ("SYS-ALK600", "AquaPure Alkaline 5-Stage Pro", "GRP-SYS", 240m, 480m, 6, "FLT-ALK600", 40),
        ("SYS-UV900", "AquaPure Whole-House UV Max", "GRP-SYS", 450m, 890m, 12, "FLT-UV900", 40),
        ("FLT-RO400", "RO400 Replacement Cartridge Set", "GRP-FLT", 22m, 55m, 6, null, 120),
        ("FLT-ALK600", "ALK600 Alkaline Filter Pack", "GRP-FLT", 35m, 85m, 6, null, 120),
        ("FLT-UV900", "UV900 Whole-House Filter & Lamp Kit", "GRP-FLT", 65m, 150m, 12, null, 120)
    ];

    // item code, description, primary image, two extra gallery views
    // Gallery JSON stores only the additional views; the primary image is added first by the UI.
    private static readonly (
        string ItemCode,
        string Description,
        string ImageUrl,
        string GalleryImagesJson)[] StorefrontMedia =
    [
        ("SYS-RO400",
            "Compact four-stage reverse osmosis system for clean, great-tasting water at the kitchen sink. Includes installer-friendly fittings and a six-month cartridge life.",
            "/images/storefront/filtration-ro.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]"""),
        ("SYS-ALK600",
            "Five-stage alkaline filtration with remineralisation for balanced pH and smoother taste. Designed for busy family kitchens.",
            "/images/storefront/filtration-alkaline.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]"""),
        ("SYS-UV900",
            "Whole-house UV purification for high-demand homes. Protects every tap with a twelve-month lamp and filter service cycle.",
            "/images/storefront/filtration-uv.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]"""),
        ("FLT-RO400",
            "Genuine RO400 replacement cartridge set. Restores flow rate and taste; replace every six months for peak performance.",
            "/images/storefront/filter-cartridge.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]"""),
        ("FLT-ALK600",
            "Alkaline filter pack with remineralisation media. Keeps the ALK600 system delivering consistent pH and clean water.",
            "/images/storefront/filter-pack.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]"""),
        ("FLT-UV900",
            "Annual UV lamp and filter kit for the Whole-House UV Max system. Maintain sterilisation performance with one simple service.",
            "/images/storefront/filter-uv-kit.svg",
            """["/images/storefront/filtration-lifestyle.svg","/images/storefront/filtration-detail.svg"]""")
    ];

    // company name, contact first name, contact last name, city
    private static readonly (
        string CompanyName,
        string FirstName,
        string LastName,
        string City)[] SeedCustomers =
    [
        ("Willow Creek Residence", "James", "Miller", "Seattle, WA"),
        ("Harborview Family Homes", "Mary", "Nguyen", "Portland, OR"),
        ("Cedar Grove Household", "Robert", "Garcia", "Austin, TX"),
        ("Maple Ridge Residence", "Patricia", "Johnson", "Denver, CO"),
        ("Sunsetbay Apartments", "David", "Chen", "San Jose, CA"),
        ("Pinecrest Family Home", "Jennifer", "Brooks", "Chicago, IL"),
        ("Riverstone Residence", "Michael", "Taylor", "Boston, MA"),
        ("Oakwood Household", "Linda", "Foster", "Atlanta, GA"),
        ("Lakeshore Family Homes", "William", "Rivera", "Dallas, TX"),
        ("Silvermaple Residence", "Elizabeth", "Patel", "Minneapolis, MN"),
        ("Brookfield Household", "John", "Anderson", "Phoenix, AZ"),
        ("Meadowbrook Apartments", "Susan", "Kim", "Salt Lake City, UT"),
        ("Highland Park Residence", "Richard", "Thompson", "Nashville, TN"),
        ("Rosewood Family Home", "Jessica", "Martinez", "Charlotte, NC"),
        ("Northgate Household", "Thomas", "White", "Columbus, OH"),
        ("Foxhollow Residence", "Sarah", "Harris", "Tampa, FL"),
        ("Greenvale Family Homes", "Daniel", "Clark", "Sacramento, CA"),
        ("Stonebridge Residence", "Nancy", "Lewis", "Kansas City, MO"),
        ("Eastwood Household", "Matthew", "Walker", "Raleigh, NC"),
        ("Clearwater Family Home", "Karen", "Young", "Boise, ID")
    ];

    private static readonly string[] StreetNames =
    [
        "Cedar Avenue", "Harbor Parkway", "Pioneer Lane", "Highland Avenue",
        "River Road", "Market Street", "Union Square", "Crestview Drive"
    ];

    // Ten device installations. Customers 0-5 carry assets that fall due or go
    // overdue within the next month; customers 6-9 are serviced by the repeat deals.
    private static readonly (int Customer, string ProductCode, int DaysAgo)[] Installations =
    [
        (0, "SYS-UV900", 340),
        (1, "SYS-RO400", 200),
        (2, "SYS-ALK600", 185),
        (3, "SYS-RO400", 175),
        (4, "SYS-ALK600", 165),
        (5, "SYS-RO400", 155),
        (6, "SYS-UV900", 200),
        (7, "SYS-ALK600", 160),
        (8, "SYS-RO400", 155),
        (9, "SYS-UV900", 170)
    ];

    // Returning customers buying the cartridge that fits their installed system.
    private static readonly (int Customer, string ProductCode, int DaysAgo)[] Replacements =
    [
        (0, "FLT-UV900", 120),
        (6, "FLT-UV900", 60),
        (7, "FLT-ALK600", 45),
        (8, "FLT-RO400", 30),
        (9, "FLT-UV900", 15)
    ];

    // New sales and upcoming renewals; customers 11 and 13 keep their deals idle
    // for 12 and 10 days so the 7-day stale-deal alert has data to surface.
    private static readonly (
        int Customer,
        string ProductCode,
        DealStage Stage,
        int PurchaseDaysAgo,
        int UpdatedDaysAgo)[] OpenDeals =
    [
        (10, "SYS-RO400", DealStage.Lead, 3, 3),
        (11, "SYS-ALK600", DealStage.Qualified, 12, 12),
        (1, "FLT-RO400", DealStage.Proposal, 5, 5),
        (13, "SYS-UV900", DealStage.Negotiation, 10, 10),
        (4, "FLT-ALK600", DealStage.Proposal, 2, 2)
    ];

    private static readonly (
        int Customer,
        ActivityType Type,
        string Subject,
        int DaysOffset,
        bool IsCompleted)[] SeedActivities =
    [
        (0, ActivityType.Call, "Confirm whole-house UV installation date", -3, true),
        (1, ActivityType.Email, "Send RO400 cartridge replacement quote", -2, false),
        (2, ActivityType.Call, "Schedule alkaline filter service", 2, false),
        (3, ActivityType.Note, "Customer reported low water pressure", -5, true),
        (4, ActivityType.Email, "Follow up on filter renewal reminder", 4, false),
        (5, ActivityType.Meeting, "Review whole-house system options", 7, false),
        (11, ActivityType.Call, "Qualify new alkaline system lead", -10, true),
        (13, ActivityType.Email, "Send UV Max proposal", -9, false)
    ];

    /// <summary>
    /// Seeds the default logins and, on a new or legacy database, replaces the
    /// placeholder catalogue with the water-filtration and hydration dataset.
    /// Restarts leave an already-seeded database untouched.
    /// </summary>
    /// <param name="adminInitialPassword">
    /// Password for a newly created admin account. When null (for example in
    /// Production without ADMIN_INITIAL_PASSWORD), no default admin is created.
    /// </param>
    public static async Task SeedAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken = default,
        string? adminInitialPassword = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Default logins must exist even when CRM records were seeded earlier.
        // await SeedDefaultUsersAsync(context, adminInitialPassword, cancellationToken);
        await RemoveLegacyPlaceholderDataAsync(context, cancellationToken);
        await SeedCatalogAsync(context, cancellationToken);

        if (await context.Companies.AnyAsync(cancellationToken))
        {
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var random = new Random(42);
        var companies = new List<Company>(SeedCustomers.Length);
        var contacts = new List<Contact>(SeedCustomers.Length);

        for (var i = 0; i < SeedCustomers.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var (companyName, _, _, city) = SeedCustomers[i];
            var slug = new string(companyName.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
            var createdAtUtc = nowUtc.AddDays(-random.Next(120, 500));

            companies.Add(new Company
            {
                Name = companyName,
                Industry = "Residential",
                Website = $"https://www.{slug}.example.com",
                Phone = $"+1-555-{1000 + i * 13}",
                Address = $"{100 + i * 7} {StreetNames[i % StreetNames.Length]}, {city}",
                CreatedAtUtc = createdAtUtc
            });
        }

        await context.Companies.AddRangeAsync(companies, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        for (var i = 0; i < SeedCustomers.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var (_, firstName, lastName, _) = SeedCustomers[i];
            var slug = new string(companies[i].Name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

            contacts.Add(new Contact
            {
                FirstName = firstName,
                LastName = lastName,
                Email = $"{firstName}.{lastName}@{slug}.example.com".ToLowerInvariant(),
                Phone = $"+1-555-{2000 + i * 11}",
                JobTitle = "Homeowner",
                CompanyId = companies[i].Id,
                CreatedAtUtc = companies[i].CreatedAtUtc.AddDays(5)
            });
        }

        await context.Contacts.AddRangeAsync(contacts, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var productsByCode = await context.Products
            .Include(p => p.ProductGroup)
            .ToDictionaryAsync(p => p.ItemCode, cancellationToken);
        var deals = BuildDeals(companies, contacts, productsByCode, nowUtc, random);

        await context.Deals.AddRangeAsync(deals, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await ApplySeedStockEffectsAsync(context, deals, productsByCode, cancellationToken);
        await SeedFilterAssetsAsync(context, companies, contacts, productsByCode, nowUtc, cancellationToken);
        await SeedActivitiesAsync(context, contacts, nowUtc, cancellationToken);
    }

    // <Default Admin and User>
    // private static async Task SeedDefaultUsersAsync(
    //     ApplicationDbContext context,
    //     string? adminInitialPassword,
    //     CancellationToken cancellationToken)
    // {
    //     var passwordHasher = new PasswordHasher<AppUser>();
    //     var admin = await context.Users
    //         .FirstOrDefaultAsync(u => u.Email == "admin@crm.local", cancellationToken);
    //     if (admin is null)
    //     {
    //         if (string.IsNullOrWhiteSpace(adminInitialPassword))
    //         {
    //             Console.Error.WriteLine(
    //                 "ADMIN_INITIAL_PASSWORD is not set; skipping creation of admin@crm.local.");
    //         }
    //         else
    //         {
    //             admin = new AppUser
    //             {
    //                 FullName = "Admin User",
    //                 Email = "admin@crm.local",
    //                 Role = UserRole.Admin,
    //                 JobTitle = "CRM Administrator",
    //                 MonthlySalesQuota = 100000m,
    //                 CreatedAtUtc = DateTime.UtcNow
    //             };
    //             admin.PasswordHash = passwordHasher.HashPassword(admin, adminInitialPassword);
    //             context.Users.Add(admin);
    //         }
    //     }
    //     else
    //     {
    //         if (admin.Role != UserRole.Admin)
    //         {
    //             admin.Role = UserRole.Admin;
    //         }

    //         if (admin.MonthlySalesQuota is 0m or 50000m)
    //         {
    //             admin.MonthlySalesQuota = 100000m;
    //         }
    //     }

    //     var salesRep = await context.Users
    //         .FirstOrDefaultAsync(u => u.Email == "sales@crm.local", cancellationToken);
    //     if (salesRep is null)
    //     {
    //         salesRep = new AppUser
    //         {
    //             FullName = "Sam Sales",
    //             Email = "sales@crm.local",
    //             Role = UserRole.SalesRep,
    //             JobTitle = "Sales Representative",
    //             MonthlySalesQuota = 50000m,
    //             CreatedAtUtc = DateTime.UtcNow
    //         };
    //         salesRep.PasswordHash = passwordHasher.HashPassword(salesRep, "Sales123!");
    //         context.Users.Add(salesRep);
    //     }
    //     else if (salesRep.MonthlySalesQuota == 0m)
    //     {
    //         salesRep.MonthlySalesQuota = 50000m;
    //     }

    //     await context.SaveChangesAsync(cancellationToken);
    // }

    /// <Default Admin and User>

    private static async Task RemoveLegacyPlaceholderDataAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        string[] legacyGroupCodes = ["GRP-HW", "GRP-NW", "GRP-SW", "GRP-SV"];
        var hasLegacyCatalog =
            await context.ProductGroups.AnyAsync(g => legacyGroupCodes.Contains(g.GroupCode), cancellationToken)
            || await context.Products.AnyAsync(p => p.ItemCode.StartsWith("PRD-"), cancellationToken);
        if (!hasLegacyCatalog)
        {
            return;
        }

        // FK-safe order; Users are deliberately preserved so logins keep working.
        await context.Database.ExecuteSqlRawAsync("DELETE FROM DealItems", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM CustomerFilterAssets", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Deals", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Activities", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Contacts", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Companies", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Products", cancellationToken);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM ProductGroups", cancellationToken);
        context.ChangeTracker.Clear();
    }

    private static async Task SeedCatalogAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var existingGroupCodes = (await context.ProductGroups
            .Select(g => g.GroupCode)
            .ToListAsync(cancellationToken)).ToHashSet();
        var catalogChanged = false;

        foreach (var (groupCode, name) in SeedProductGroups)
        {
            if (!existingGroupCodes.Add(groupCode))
            {
                continue;
            }

            context.ProductGroups.Add(new ProductGroup { GroupCode = groupCode, Name = name });
            catalogChanged = true;
        }

        if (catalogChanged)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        var groups = await context.ProductGroups
            .ToDictionaryAsync(g => g.GroupCode, cancellationToken);
        var existingItemCodes = (await context.Products
            .Select(p => p.ItemCode)
            .ToListAsync(cancellationToken)).ToHashSet();

        foreach (var (itemCode, name, groupCode, cost, price, lifespan, _, stock) in SeedProducts)
        {
            if (!existingItemCodes.Add(itemCode))
            {
                continue;
            }

            var media = StorefrontMedia.FirstOrDefault(m => m.ItemCode == itemCode);
            context.Products.Add(new Product
            {
                ItemCode = itemCode,
                Name = name,
                ProductGroupId = groups[groupCode].Id,
                DefaultUnitCost = cost,
                DefaultSalePrice = price,
                StockQuantity = stock,
                FilterLifespanMonths = lifespan,
                Description = media.Description,
                ImageUrl = media.ImageUrl,
                GalleryImagesJson = media.GalleryImagesJson,
                IsStorefrontVisible = true
            });
            catalogChanged = true;
        }

        if (catalogChanged)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        // Replacement links point at products inserted in the batch above.
        var products = await context.Products
            .ToDictionaryAsync(p => p.ItemCode, cancellationToken);
        var linksChanged = false;

        foreach (var spec in SeedProducts)
        {
            if (spec.ReplacementCode is null ||
                !products.TryGetValue(spec.ItemCode, out var product) ||
                !products.TryGetValue(spec.ReplacementCode, out var cartridge))
            {
                continue;
            }

            if (product.ReplacementProductId != cartridge.Id)
            {
                product.ReplacementProductId = cartridge.Id;
                linksChanged = true;
            }

            if (product.FilterLifespanMonths != spec.Lifespan)
            {
                product.FilterLifespanMonths = spec.Lifespan;
                linksChanged = true;
            }
        }

        if (linksChanged)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        await ApplyStorefrontMediaAsync(context, cancellationToken);
    }

    /// <summary>
    /// Backfills storefront media for seeded products on databases created
    /// before the storefront fields existed. Non-empty values are left alone so
    /// staff edits in the warehouse screen survive restarts.
    /// </summary>
    private static async Task ApplyStorefrontMediaAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var products = await context.Products.ToListAsync(cancellationToken);
        var changed = false;

        foreach (var product in products)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var media = StorefrontMedia.FirstOrDefault(m => m.ItemCode == product.ItemCode);
            if (media.ItemCode is null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(product.Description))
            {
                product.Description = media.Description;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                product.ImageUrl = media.ImageUrl;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(product.GalleryImagesJson))
            {
                product.GalleryImagesJson = media.GalleryImagesJson;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static List<Deal> BuildDeals(
        IReadOnlyList<Company> companies,
        IReadOnlyList<Contact> contacts,
        IReadOnlyDictionary<string, Product> productsByCode,
        DateTime nowUtc,
        Random random)
    {
        var deals = new List<Deal>();
        var sequence = 1;

        foreach (var spec in Installations)
        {
            var product = productsByCode[spec.ProductCode];
            var company = companies[spec.Customer];
            var purchaseDate = nowUtc.AddDays(-spec.DaysAgo);

            deals.Add(CreateSeedDeal(
                sequence++,
                $"{company.Name} - {product.Name} installation",
                company,
                contacts[spec.Customer],
                DealStage.ClosedWon,
                purchaseDate,
                purchaseDate.AddDays(2),
                nowUtc,
                product,
                random));
        }

        foreach (var spec in Replacements)
        {
            var cartridge = productsByCode[spec.ProductCode];
            var device = productsByCode.Values.First(p => p.ReplacementProductId == cartridge.Id);
            var company = companies[spec.Customer];
            var purchaseDate = nowUtc.AddDays(-spec.DaysAgo);

            deals.Add(CreateSeedDeal(
                sequence++,
                $"Filter Replacement - {device.Name}",
                company,
                contacts[spec.Customer],
                DealStage.ClosedWon,
                purchaseDate,
                purchaseDate.AddDays(1),
                nowUtc,
                cartridge,
                random));
        }

        foreach (var spec in OpenDeals)
        {
            var product = productsByCode[spec.ProductCode];
            var company = companies[spec.Customer];
            var purchaseDate = nowUtc.AddDays(-spec.PurchaseDaysAgo);
            var isCartridge = product.ReplacementProductId is null;
            var title = isCartridge
                ? $"Filter renewal - {productsByCode.Values.First(p => p.ReplacementProductId == product.Id).Name}"
                : $"{company.Name} - {product.Name} installation";

            deals.Add(CreateSeedDeal(
                sequence++,
                title,
                company,
                contacts[spec.Customer],
                spec.Stage,
                purchaseDate,
                nowUtc.AddDays(-spec.UpdatedDaysAgo),
                nowUtc,
                product,
                random));
        }

        return deals;
    }

    private static Deal CreateSeedDeal(
        int sequence,
        string title,
        Company company,
        Contact contact,
        DealStage stage,
        DateTime purchaseDate,
        DateTime updatedAtUtc,
        DateTime nowUtc,
        Product product,
        Random random)
    {
        // Deterministic 95%-105% negotiated price variation per order.
        var negotiatedPrice = Math.Round(
            product.DefaultSalePrice * (0.95m + (decimal)random.NextDouble() * 0.10m), 2);
        var item = new DealItem
        {
            ProductId = product.Id,
            Quantity = 1,
            UnitCost = product.DefaultUnitCost,
            UnitSalePrice = negotiatedPrice
        };
        var isWon = stage == DealStage.ClosedWon;

        return new Deal
        {
            PurchaseOrderNumber = $"PO-{nowUtc.Year}-{sequence:0000}",
            Title = title,
            PurchaseDate = purchaseDate,
            Stage = stage,
            Amount = Math.Round(item.TotalSalePrice, 2),
            EstimatedCost = Math.Round(item.TotalCost, 2),
            IsStockDeducted = isWon,
            CompanyId = company.Id,
            ContactId = contact.Id,
            ExpectedCloseDate = isWon ? purchaseDate.AddDays(7) : nowUtc.AddDays(14 + sequence),
            CreatedAtUtc = purchaseDate.AddDays(-1),
            UpdatedAtUtc = updatedAtUtc,
            Items = { item }
        };
    }

    private static async Task ApplySeedStockEffectsAsync(
        ApplicationDbContext context,
        IReadOnlyList<Deal> deals,
        IReadOnlyDictionary<string, Product> productsByCode,
        CancellationToken cancellationToken)
    {
        var productsById = productsByCode.Values.ToDictionary(p => p.Id);

        foreach (var deal in deals.Where(d => d.IsStockDeducted))
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var item in deal.Items)
            {
                if (productsById.TryGetValue(item.ProductId, out var product))
                {
                    product.StockQuantity = Math.Max(0, product.StockQuantity - item.Quantity);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedFilterAssetsAsync(
        ApplicationDbContext context,
        IReadOnlyList<Company> companies,
        IReadOnlyList<Contact> contacts,
        IReadOnlyDictionary<string, Product> productsByCode,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var assets = new List<CustomerFilterAsset>();

        foreach (var spec in Installations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var device = productsByCode[spec.ProductCode];
            if (device.ReplacementProductId is not int cartridgeId)
            {
                continue;
            }

            var installedDate = nowUtc.AddDays(-spec.DaysAgo);
            assets.Add(new CustomerFilterAsset
            {
                CompanyId = companies[spec.Customer].Id,
                ContactId = contacts[spec.Customer].Id,
                DeviceProductId = device.Id,
                ReplacementProductId = cartridgeId,
                InstalledDate = installedDate,
                LastFilterChangedDate = installedDate,
                NextFilterDueDate = installedDate.AddMonths(device.FilterLifespanMonths ?? 6),
                IsActive = true
            });
        }

        foreach (var spec in Replacements)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var cartridge = productsByCode[spec.ProductCode];
            var companyId = companies[spec.Customer].Id;
            var asset = assets.FirstOrDefault(a =>
                a.CompanyId == companyId && a.ReplacementProductId == cartridge.Id);
            if (asset is null)
            {
                continue;
            }

            var changedDate = nowUtc.AddDays(-spec.DaysAgo);
            asset.LastFilterChangedDate = changedDate;
            asset.NextFilterDueDate = changedDate.AddMonths(cartridge.FilterLifespanMonths ?? 6);
        }

        await context.CustomerFilterAssets.AddRangeAsync(assets, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedActivitiesAsync(
        ApplicationDbContext context,
        IReadOnlyList<Contact> contacts,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var activities = new List<Activity>();

        foreach (var spec in SeedActivities)
        {
            cancellationToken.ThrowIfCancellationRequested();

            activities.Add(new Activity
            {
                Type = spec.Type,
                Subject = spec.Subject,
                Notes = "Water filtration follow-up recorded during seed data setup.",
                DueDate = nowUtc.AddDays(spec.DaysOffset),
                IsCompleted = spec.IsCompleted,
                ContactId = contacts[spec.Customer].Id,
                CreatedAtUtc = nowUtc.AddDays(spec.DaysOffset - 1)
            });
        }

        await context.Activities.AddRangeAsync(activities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
