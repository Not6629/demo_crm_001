#nullable enable

using System.ComponentModel.DataAnnotations;
using System.Text;
using DemoCrm.Data;
using DemoCrm.Models;
using DemoCrm.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace DemoCrm.Services;

/// <summary>
/// EF Core backed implementation of the CRM business operations.
/// </summary>
public sealed class CrmService : ICrmService
{
    private readonly ApplicationDbContext _context;

    public CrmService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        var totalCompanies = await _context.Companies
            .AsNoTracking()
            .CountAsync(ct);

        var totalContacts = await _context.Contacts
            .AsNoTracking()
            .CountAsync(ct);

        // SQLite does not translate decimal aggregation reliably, so fetch the
        // rows once and do the money calculations in memory.
        var deals = await _context.Deals
            .AsNoTracking()
            .Include(d => d.Company)
            .ToListAsync(ct);

        var dealsByStage = Enum.GetValues<DealStage>().ToDictionary(stage => stage, _ => 0);
        foreach (var deal in deals)
        {
            dealsByStage[deal.Stage]++;
        }

        var openPipelineValue = deals
            .Where(d => d.Stage is not (DealStage.ClosedWon or DealStage.ClosedLost))
            .Sum(d => d.Amount);

        var wonRevenue = deals
            .Where(d => d.Stage == DealStage.ClosedWon)
            .Sum(d => d.Amount);

        var recentDeals = deals
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(5)
            .Select(d => new RecentDealDto
            {
                Id = d.Id,
                Title = d.Title,
                CompanyName = d.Company?.Name ?? "—",
                Amount = d.Amount,
                Stage = d.Stage,
                CreatedAtUtc = d.CreatedAtUtc,
                UpdatedAtUtc = d.UpdatedAtUtc
            })
            .ToList();

        var upcomingActivities = await _context.Activities
            .AsNoTracking()
            .Include(a => a.Contact)
            .Where(a => !a.IsCompleted)
            .OrderBy(a => a.DueDate.HasValue ? 0 : 1)
            .ThenBy(a => a.DueDate)
            .Take(5)
            .ToListAsync(ct);

        var upcoming = upcomingActivities
            .Select(a => new UpcomingActivityDto
            {
                Id = a.Id,
                Subject = a.Subject,
                ContactId = a.ContactId,
                ContactName = a.Contact is null
                    ? "Unknown contact"
                    : $"{a.Contact.FirstName} {a.Contact.LastName}".Trim(),
                Type = a.Type,
                DueDate = a.DueDate,
                Notes = a.Notes,
                IsCompleted = a.IsCompleted
            })
            .ToList();

        return new DashboardSummaryDto
        {
            TotalCompanies = totalCompanies,
            TotalContacts = totalContacts,
            OpenPipelineValue = openPipelineValue,
            WonRevenue = wonRevenue,
            DealsByStage = dealsByStage,
            RecentDeals = recentDeals,
            UpcomingActivities = upcoming
        };
    }

    // ---------------- Companies ----------------

    public async Task<IReadOnlyList<Company>> GetAllCompaniesAsync(
        string? search = null,
        CancellationToken ct = default)
    {
        return await BuildCompanyQuery(search)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);
    }

    public async Task<PagedResult<Company>> GetCompaniesPageAsync(
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = BuildCompanyQuery(search);
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(ct);

        return new PagedResult<Company>
        {
            Items = items,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    private IQueryable<Company> BuildCompanyQuery(string? search)
    {
        var query = _context.Companies
            .AsNoTracking()
            .Include(c => c.Contacts)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Split on whitespace so searches such as "acme retail" narrow the
            // results instead of looking for one impossible literal substring.
            var terms = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
            {
                query = query.Where(c =>
                    c.Name.Contains(term) ||
                    (c.Industry != null && c.Industry.Contains(term)));
            }
        }

        return query;
    }

    public async Task<Company?> GetCompanyByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Companies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Contacts)
            .Include(c => c.Deals)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Company> CreateCompanyAsync(Company company, CancellationToken ct = default)
    {
        if (company.CreatedAtUtc == default)
        {
            company.CreatedAtUtc = DateTime.UtcNow;
        }

        await _context.Companies.AddAsync(company, ct);
        await _context.SaveChangesAsync(ct);
        return company;
    }

    public async Task<Company?> UpdateCompanyAsync(Company company, CancellationToken ct = default)
    {
        var existing = await _context.Companies.FirstOrDefaultAsync(c => c.Id == company.Id, ct);
        if (existing is null)
        {
            return null;
        }

        existing.Name = company.Name;
        existing.Industry = company.Industry;
        existing.Website = company.Website;
        existing.Phone = company.Phone;
        existing.Address = company.Address;

        await _context.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteCompanyAsync(int id, CancellationToken ct = default)
    {
        var company = await _context.Companies.FindAsync(new object[] { id }, ct);
        if (company is null)
        {
            return false;
        }

        _context.Companies.Remove(company);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    // ---------------- Contacts ----------------

    public async Task<IReadOnlyList<Contact>> GetAllContactsAsync(
        string? search = null,
        int? companyId = null,
        CancellationToken ct = default)
    {
        return await BuildContactQuery(search, companyId)
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync(ct);
    }

    public async Task<PagedResult<Contact>> GetContactsPageAsync(
        string? search = null,
        int? companyId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = BuildContactQuery(search, companyId);
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ThenBy(c => c.Id)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(ct);

        return new PagedResult<Contact>
        {
            Items = items,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    private IQueryable<Contact> BuildContactQuery(string? search, int? companyId)
    {
        var query = _context.Contacts
            .AsNoTracking()
            .Include(c => c.Company)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(c => c.CompanyId == companyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var terms = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
            {
                query = query.Where(c =>
                    c.FirstName.Contains(term) ||
                    c.LastName.Contains(term) ||
                    (c.Email != null && c.Email.Contains(term)) ||
                    (c.JobTitle != null && c.JobTitle.Contains(term)));
            }
        }

        return query;
    }

    public async Task<Contact?> GetContactByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Contacts
            .AsNoTracking()
            .Include(c => c.Company)
            .Include(c => c.Activities)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Contact> CreateContactAsync(Contact contact, CancellationToken ct = default)
    {
        if (contact.CreatedAtUtc == default)
        {
            contact.CreatedAtUtc = DateTime.UtcNow;
        }

        await _context.Contacts.AddAsync(contact, ct);
        await _context.SaveChangesAsync(ct);
        return contact;
    }

    public async Task<Contact?> UpdateContactAsync(Contact contact, CancellationToken ct = default)
    {
        var existing = await _context.Contacts.FirstOrDefaultAsync(c => c.Id == contact.Id, ct);
        if (existing is null)
        {
            return null;
        }

        existing.FirstName = contact.FirstName;
        existing.LastName = contact.LastName;
        existing.Email = contact.Email;
        existing.Phone = contact.Phone;
        existing.JobTitle = contact.JobTitle;
        existing.CompanyId = contact.CompanyId;

        await _context.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteContactAsync(int id, CancellationToken ct = default)
    {
        var contact = await _context.Contacts.FindAsync(new object[] { id }, ct);
        if (contact is null)
        {
            return false;
        }

        _context.Contacts.Remove(contact);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    // ---------------- Deals ----------------

    public async Task<IReadOnlyList<Deal>> GetAllDealsAsync(CancellationToken ct = default)
    {
        return await _context.Deals
            .AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.Company)
            .Include(d => d.Contact)
            .Include(d => d.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.ProductGroup)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<string> GetNextPurchaseOrderNumberAsync(
        DateTime? purchaseDate = null,
        CancellationToken ct = default)
    {
        return await GeneratePurchaseOrderNumberAsync((purchaseDate ?? DateTime.UtcNow).Year, ct);
    }

    public async Task<Deal> CreateDealAsync(Deal deal, CancellationToken ct = default)
    {
        if (deal.CreatedAtUtc == default)
        {
            deal.CreatedAtUtc = DateTime.UtcNow;
        }

        // A newly raised order starts out as freshly touched.
        deal.UpdatedAtUtc = deal.CreatedAtUtc;

        if (deal.PurchaseDate == default)
        {
            deal.PurchaseDate = DateTime.UtcNow;
        }

        if (string.IsNullOrWhiteSpace(deal.PurchaseOrderNumber))
        {
            deal.PurchaseOrderNumber = await GeneratePurchaseOrderNumberAsync(deal.PurchaseDate.Year, ct);
        }

        RecalculateDealTotals(deal);
        await DeductStockAsync(deal, ct);

        await _context.Deals.AddAsync(deal, ct);
        await _context.SaveChangesAsync(ct);

        // A deal created straight into ClosedWon still installs/services filters.
        await SyncFilterLifecycleAsync(deal, ct);
        return deal;
    }

    public async Task<Deal?> UpdateDealAsync(Deal deal, CancellationToken ct = default)
    {
        var existing = await _context.Deals
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == deal.Id, ct);
        if (existing is null)
        {
            return null;
        }

        var wasWon = existing.Stage == DealStage.ClosedWon;

        // Reverse the old stock effect before applying the new item set.
        await RestoreStockAsync(existing, ct);

        // Covers header edits and every DealItem save routed through this method.
        existing.UpdatedAtUtc = DateTime.UtcNow;
        existing.Title = deal.Title;
        existing.PurchaseDate = deal.PurchaseDate == default ? existing.PurchaseDate : deal.PurchaseDate;
        existing.Amount = deal.Amount;
        existing.EstimatedCost = deal.EstimatedCost;
        existing.Stage = deal.Stage;
        existing.ExpectedCloseDate = deal.ExpectedCloseDate;
        existing.CompanyId = deal.CompanyId;
        existing.ContactId = deal.ContactId;

        SyncDealItems(existing, deal.Items);
        RecalculateDealTotals(existing);
        await DeductStockAsync(existing, ct);

        await _context.SaveChangesAsync(ct);

        if (!wasWon && existing.Stage == DealStage.ClosedWon)
        {
            await SyncFilterLifecycleAsync(existing, ct);
        }

        return existing;
    }

    public async Task<Deal?> UpdateDealStageAsync(int id, DealStage stage, CancellationToken ct = default)
    {
        var deal = await _context.Deals
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return null;
        }

        if (deal.Stage == stage)
        {
            return deal;
        }

        var wasWon = deal.Stage == DealStage.ClosedWon;

        await RestoreStockAsync(deal, ct);
        deal.Stage = stage;
        deal.UpdatedAtUtc = DateTime.UtcNow;
        await DeductStockAsync(deal, ct);

        await _context.SaveChangesAsync(ct);

        if (!wasWon && deal.Stage == DealStage.ClosedWon)
        {
            await SyncFilterLifecycleAsync(deal, ct);
        }

        return deal;
    }

    public async Task<bool> DeleteDealAsync(int id, CancellationToken ct = default)
    {
        var deal = await _context.Deals
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (deal is null)
        {
            return false;
        }

        await RestoreStockAsync(deal, ct);
        _context.Deals.Remove(deal);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<Deal>> GetStaleDealsAsync(
        int staleDays = 7,
        CancellationToken ct = default)
    {
        var cutoffUtc = DateTime.UtcNow.AddDays(-Math.Max(0, staleDays));

        return await _context.Deals
            .AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.Company)
            .Include(d => d.Contact)
            .Where(d => d.Stage != DealStage.ClosedWon
                     && d.Stage != DealStage.ClosedLost
                     && d.UpdatedAtUtc <= cutoffUtc)
            .OrderBy(d => d.UpdatedAtUtc)
            .ThenBy(d => d.Id)
            .ToListAsync(ct);
    }

    public async Task<bool> SnoozeOrTouchDealAsync(int dealId, CancellationToken ct = default)
    {
        var deal = await _context.Deals.FindAsync(new object[] { dealId }, ct);
        if (deal is null)
        {
            return false;
        }

        deal.UpdatedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return true;
    }

    // ---------------- Water filtration lifecycle ----------------

    public async Task<IReadOnlyList<CustomerFilterAsset>> GetDueFilterRenewalsAsync(
        int daysAhead = 30,
        CancellationToken ct = default)
    {
        var cutoffUtc = DateTime.UtcNow.AddDays(Math.Max(0, daysAhead));

        return await BuildFilterAssetQuery()
            .Where(a => a.IsActive && a.NextFilterDueDate <= cutoffUtc)
            .OrderBy(a => a.NextFilterDueDate)
            .ThenBy(a => a.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CustomerFilterAsset>> GetFilterAssetsByCompanyIdAsync(
        int companyId,
        CancellationToken ct = default)
    {
        return await BuildFilterAssetQuery()
            .Where(a => a.IsActive && a.CompanyId == companyId)
            .OrderBy(a => a.NextFilterDueDate)
            .ThenBy(a => a.Id)
            .ToListAsync(ct);
    }

    public async Task<Deal?> CreateFilterRenewalDealAsync(int assetId, CancellationToken ct = default)
    {
        var asset = await _context.CustomerFilterAssets
            .AsNoTracking()
            .Include(a => a.DeviceProduct)
            .Include(a => a.ReplacementProduct)
            .FirstOrDefaultAsync(a => a.Id == assetId && a.IsActive, ct);
        var cartridge = asset?.ReplacementProduct;
        if (asset is null || cartridge is null)
        {
            return null;
        }

        var nowUtc = DateTime.UtcNow;
        var deviceName = asset.DeviceProduct?.Name ?? "filtration system";
        var deal = new Deal
        {
            Title = $"Filter Replacement - {deviceName}",
            Stage = DealStage.Proposal,
            PurchaseDate = nowUtc,
            ExpectedCloseDate = nowUtc.AddDays(14),
            CompanyId = asset.CompanyId,
            ContactId = asset.ContactId,
            Items =
            {
                new DealItem
                {
                    ProductId = cartridge.Id,
                    Quantity = 1,
                    UnitCost = cartridge.DefaultUnitCost,
                    UnitSalePrice = cartridge.DefaultSalePrice
                }
            }
        };

        return await CreateDealAsync(deal, ct);
    }

    private IQueryable<CustomerFilterAsset> BuildFilterAssetQuery() =>
        _context.CustomerFilterAssets
            .AsNoTracking()
            .AsSplitQuery()
            .Include(a => a.Company)
            .Include(a => a.Contact)
            .Include(a => a.DeviceProduct)
            .Include(a => a.ReplacementProduct)
            .AsQueryable();

    /// <summary>
    /// Applies the filter lifecycle for a deal that has just become ClosedWon:
    /// device sales register a new installed asset, cartridge sales advance the
    /// service date of the matching customer asset.
    /// </summary>
    private async Task SyncFilterLifecycleAsync(Deal deal, CancellationToken ct)
    {
        if (deal.Stage != DealStage.ClosedWon || deal.Items.Count == 0)
        {
            return;
        }

        var products = await LoadProductsForDealAsync(deal, ct);
        if (products.Count == 0)
        {
            return;
        }

        var newAssets = new List<CustomerFilterAsset>();
        var assetsChanged = false;

        foreach (var item in deal.Items)
        {
            ct.ThrowIfCancellationRequested();
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                continue;
            }

            if (product.ReplacementProductId is int replacementProductId)
            {
                // Re-entering ClosedWon for the same installation must not
                // register the same device twice.
                var alreadyRegistered = await _context.CustomerFilterAssets
                    .AnyAsync(a => a.IsActive
                        && a.CompanyId == deal.CompanyId
                        && a.DeviceProductId == product.Id
                        && a.InstalledDate == deal.PurchaseDate, ct);
                if (alreadyRegistered)
                {
                    continue;
                }

                newAssets.Add(new CustomerFilterAsset
                {
                    CompanyId = deal.CompanyId,
                    ContactId = deal.ContactId,
                    DeviceProductId = product.Id,
                    ReplacementProductId = replacementProductId,
                    InstalledDate = deal.PurchaseDate,
                    LastFilterChangedDate = deal.PurchaseDate,
                    NextFilterDueDate = deal.PurchaseDate.AddMonths(product.FilterLifespanMonths ?? 6),
                    IsActive = true
                });
            }
            else if (IsReplacementCartridge(product))
            {
                // Service the oldest due asset for this customer and cartridge.
                var asset = await _context.CustomerFilterAssets
                    .Where(a => a.IsActive
                        && a.CompanyId == deal.CompanyId
                        && a.ReplacementProductId == product.Id)
                    .OrderBy(a => a.NextFilterDueDate)
                    .ThenBy(a => a.Id)
                    .FirstOrDefaultAsync(ct);
                if (asset is null)
                {
                    continue;
                }

                asset.LastFilterChangedDate = deal.PurchaseDate;
                asset.NextFilterDueDate = deal.PurchaseDate.AddMonths(product.FilterLifespanMonths ?? 6);
                assetsChanged = true;
            }
        }

        if (newAssets.Count > 0)
        {
            await _context.CustomerFilterAssets.AddRangeAsync(newAssets, ct);
        }

        if (newAssets.Count > 0 || assetsChanged)
        {
            await _context.SaveChangesAsync(ct);
        }
    }

    private const string ReplacementFilterGroupCode = "GRP-FLT";

    private static bool IsReplacementCartridge(Product product) =>
        product.ProductGroup?.GroupCode == ReplacementFilterGroupCode ||
        (product.ProductGroup?.Name?.Contains("Filter", StringComparison.OrdinalIgnoreCase) ?? false);

    /// <summary>
    /// Replaces the tracked item collection with the incoming rows, preserving
    /// IDs for edited lines and letting EF insert/delete the rest.
    /// </summary>
    private static void SyncDealItems(Deal existing, IEnumerable<DealItem> incoming)
    {
        var lines = incoming.ToList();
        var keptIds = lines.Where(i => i.Id > 0).Select(i => i.Id).ToHashSet();

        foreach (var removed in existing.Items.Where(i => !keptIds.Contains(i.Id)).ToList())
        {
            existing.Items.Remove(removed);
        }

        foreach (var line in lines)
        {
            var tracked = line.Id > 0
                ? existing.Items.FirstOrDefault(i => i.Id == line.Id)
                : null;

            if (tracked is not null)
            {
                tracked.ProductId = line.ProductId;
                tracked.Quantity = line.Quantity;
                tracked.UnitCost = line.UnitCost;
                tracked.UnitSalePrice = line.UnitSalePrice;
            }
            else
            {
                existing.Items.Add(new DealItem
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitCost = line.UnitCost,
                    UnitSalePrice = line.UnitSalePrice
                });
            }
        }
    }

    /// <summary>
    /// Deal totals are always derived from the line items when items exist.
    /// Deals without items keep their manually entered values.
    /// </summary>
    private static void RecalculateDealTotals(Deal deal)
    {
        if (deal.Items.Count == 0)
        {
            return;
        }

        deal.Amount = Math.Round(deal.Items.Sum(i => i.TotalSalePrice), 2);
        deal.EstimatedCost = Math.Round(deal.Items.Sum(i => i.TotalCost), 2);
    }

    private async Task<Dictionary<int, Product>> LoadProductsForDealAsync(
        Deal deal,
        CancellationToken ct)
    {
        var productIds = deal.Items.Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            return new Dictionary<int, Product>();
        }

        return await _context.Products
            .Include(p => p.ProductGroup)
            .Include(p => p.ReplacementProduct)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);
    }

    private async Task RestoreStockAsync(Deal deal, CancellationToken ct)
    {
        if (!deal.IsStockDeducted)
        {
            return;
        }

        var products = await LoadProductsForDealAsync(deal, ct);
        foreach (var item in deal.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.StockQuantity += item.Quantity;
            }
        }

        deal.IsStockDeducted = false;
    }

    private async Task DeductStockAsync(Deal deal, CancellationToken ct)
    {
        if (deal.IsStockDeducted || deal.Stage != DealStage.ClosedWon || deal.Items.Count == 0)
        {
            return;
        }

        var products = await LoadProductsForDealAsync(deal, ct);
        foreach (var item in deal.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.StockQuantity -= item.Quantity;
            }
        }

        deal.IsStockDeducted = true;
    }

    private Task<string> GeneratePurchaseOrderNumberAsync(int year, CancellationToken ct) =>
        GenerateNumberWithPrefixAsync($"PO-{year}-", ct);

    private Task<string> GenerateStorefrontOrderNumberAsync(
        OrderMode mode,
        DateTime purchaseDate,
        CancellationToken ct)
    {
        var source = mode == OrderMode.B2B ? "B2B" : "WEB";
        return GenerateNumberWithPrefixAsync($"{source}-{purchaseDate.Year}-", ct);
    }

    private async Task<string> GenerateNumberWithPrefixAsync(string prefix, CancellationToken ct)
    {
        var numbers = await _context.Deals
            .AsNoTracking()
            .Where(d => d.PurchaseOrderNumber.StartsWith(prefix))
            .Select(d => d.PurchaseOrderNumber)
            .ToListAsync(ct);

        var lastSequence = numbers
            .Select(number => number[prefix.Length..])
            .Where(suffix => int.TryParse(suffix, out _))
            .Select(int.Parse)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}{lastSequence + 1:D4}";
    }

    // ---------------- Public storefront ----------------

    private const string RetailCompanyName = "Storefront Retail Customers";

    public async Task<IReadOnlyList<ProductGroup>> GetStorefrontCategoriesAsync(CancellationToken ct = default)
    {
        var visibleGroupIds = await _context.Products
            .AsNoTracking()
            .Where(p => p.IsStorefrontVisible)
            .Select(p => p.ProductGroupId)
            .Distinct()
            .ToListAsync(ct);

        return await _context.ProductGroups
            .AsNoTracking()
            .Where(g => visibleGroupIds.Contains(g.Id))
            .OrderBy(g => g.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetStorefrontProductsAsync(
        string? groupCode = null,
        CancellationToken ct = default)
    {
        var query = _context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductGroup)
            .Where(p => p.IsStorefrontVisible);

        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            query = query.Where(p => p.ProductGroup.GroupCode == groupCode.Trim());
        }

        return await query
            .OrderBy(p => p.ProductGroup!.Name)
            .ThenBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<Product?> GetStorefrontProductByItemCodeAsync(
        string itemCode,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(itemCode))
        {
            return null;
        }

        var code = itemCode.Trim();
        return await _context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductGroup)
            .Include(p => p.ReplacementProduct)
            .FirstOrDefaultAsync(p => p.IsStorefrontVisible && p.ItemCode == code, ct);
    }

    public async Task<StoreOrderResult> PlaceStorefrontOrderAsync(
        StoreOrderRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var mode = request.Mode;
        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            throw new ArgumentException("A valid email address is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Phone))
        {
            throw new ArgumentException("A phone number is required.", nameof(request));
        }

        var lines = (request.Items ?? [])
            .Where(line => line is not null && line.ProductId > 0 && line.Quantity > 0)
            .GroupBy(line => line.ProductId)
            .Select(group => new StoreOrderLineRequest
            {
                ProductId = group.Key,
                Quantity = group.Sum(line => line.Quantity)
            })
            .ToList();
        if (lines.Count == 0)
        {
            throw new ArgumentException("Your cart is empty.", nameof(request));
        }

        var productIds = lines.Select(line => line.ProductId).ToList();
        var visibleProducts = await _context.Products
            .AsNoTracking()
            .Include(p => p.ProductGroup)
            .Where(p => p.IsStorefrontVisible && productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var line in lines)
        {
            if (!visibleProducts.TryGetValue(line.ProductId, out var product))
            {
                throw new InvalidOperationException("One of the products in your cart is no longer available.");
            }

            if (product.StockQuantity <= 0 || line.Quantity > product.StockQuantity)
            {
                throw new InvalidOperationException(
                    $"Only {Math.Max(0, product.StockQuantity)} unit(s) of {product.Name} are available.");
            }
        }

        var hasPromo = string.Equals(
            request.PromoCode?.Trim(),
            StoreCartService.HydratePromoCode,
            StringComparison.OrdinalIgnoreCase);
        var promoNote = hasPromo ? $" Promo {StoreCartService.HydratePromoCode} applied (5% off)." : string.Empty;

        var nowUtc = DateTime.UtcNow;
        Company company;
        Contact contact;
        string customerName;
        string title;
        string? notes;

        if (mode == OrderMode.B2C)
        {
            var fullName = request.FullName?.Trim();
            var shippingAddress = request.ShippingAddress?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(shippingAddress))
            {
                throw new ArgumentException("Full name and shipping address are required for an instant purchase.", nameof(request));
            }

            // Retail shoppers stay company-free; the shared placeholder company
            // only satisfies the purchase order's required company foreign key.
            company = await GetOrCreateRetailCompanyAsync(ct);
            contact = await _context.Contacts
                .FirstOrDefaultAsync(c => c.CompanyId == null && c.Email == email, ct)
                ?? new Contact { Email = email, CreatedAtUtc = nowUtc };
            if (contact.Id == 0)
            {
                var (firstName, lastName) = SplitName(fullName);
                contact.FirstName = firstName;
                contact.LastName = lastName;
                contact.Phone = request.Phone?.Trim();
                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync(ct);
            }

            customerName = fullName;
            title = $"Web order - {fullName}";
            notes = Truncate(
                $"Storefront instant purchase. Ship to: {shippingAddress}.{promoNote}",
                1000);
        }
        else
        {
            var companyName = request.CompanyName?.Trim();
            var contactName = request.ContactName?.Trim();
            if (string.IsNullOrWhiteSpace(companyName) || string.IsNullOrWhiteSpace(contactName))
            {
                throw new ArgumentException("Company name and contact name are required for a bulk quote.", nameof(request));
            }

            var normalizedCompanyName = companyName.ToLowerInvariant();
            company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Name.ToLower() == normalizedCompanyName, ct)
                ?? new Company
                {
                    Name = companyName,
                    Industry = "B2B Storefront",
                    CreatedAtUtc = nowUtc
                };
            if (company.Id == 0)
            {
                _context.Companies.Add(company);
                await _context.SaveChangesAsync(ct);
            }

            if (!string.IsNullOrWhiteSpace(request.TaxId) && string.IsNullOrWhiteSpace(company.TaxId))
            {
                company.TaxId = request.TaxId.Trim();
            }

            contact = await _context.Contacts
                .FirstOrDefaultAsync(c => c.CompanyId == company.Id && c.Email == email, ct)
                ?? new Contact
                {
                    CompanyId = company.Id,
                    Email = email,
                    CreatedAtUtc = nowUtc
                };
            if (contact.Id == 0)
            {
                var (firstName, lastName) = SplitName(contactName);
                contact.FirstName = firstName;
                contact.LastName = lastName;
                contact.Phone = request.Phone?.Trim();
                contact.JobTitle = "Storefront contact";
                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync(ct);
            }

            customerName = companyName;
            title = $"B2B quote - {companyName}";
            var customerNotes = string.IsNullOrWhiteSpace(request.Notes)
                ? string.Empty
                : $" Customer notes: {request.Notes.Trim()}";
            notes = Truncate($"B2B storefront quote.{customerNotes}{promoNote}", 1000);
        }

        var items = lines.Select(line =>
        {
            var product = visibleProducts[line.ProductId];
            return new DealItem
            {
                ProductId = line.ProductId,
                Quantity = line.Quantity,
                UnitCost = product.DefaultUnitCost,
                // Per-line rounding matches the cart drawer's HYDRATE5 calculation.
                UnitSalePrice = hasPromo
                    ? Math.Round(product.DefaultSalePrice * 0.95m, 2)
                    : product.DefaultSalePrice
            };
        }).ToList();

        var deal = new Deal
        {
            PurchaseOrderNumber = await GenerateStorefrontOrderNumberAsync(mode, nowUtc, ct),
            Title = Truncate(title, 200) ?? title,
            PurchaseDate = nowUtc,
            Stage = mode == OrderMode.B2C ? DealStage.ClosedWon : DealStage.Proposal,
            CompanyId = company.Id,
            ContactId = contact.Id,
            Notes = notes,
            Items = items
        };

        var saved = await CreateDealAsync(deal, ct);
        return new StoreOrderResult
        {
            PurchaseOrderNumber = saved.PurchaseOrderNumber,
            Mode = mode,
            Stage = saved.Stage,
            Total = saved.Amount,
            ItemCount = saved.Items.Sum(item => item.Quantity),
            CustomerName = customerName,
            Email = email
        };
    }

    public async Task<StoreOrderConfirmationDto?> GetStorefrontOrderAsync(
        string purchaseOrderNumber,
        CancellationToken ct = default)
    {
        var orderNumber = purchaseOrderNumber?.Trim();
        if (string.IsNullOrWhiteSpace(orderNumber) ||
            !(orderNumber.StartsWith("WEB-", StringComparison.OrdinalIgnoreCase) ||
              orderNumber.StartsWith("B2B-", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var deal = await _context.Deals
            .AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.Company)
            .Include(d => d.Contact)
            .Include(d => d.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(d => d.PurchaseOrderNumber == orderNumber, ct);
        if (deal is null)
        {
            return null;
        }

        return new StoreOrderConfirmationDto
        {
            PurchaseOrderNumber = deal.PurchaseOrderNumber,
            Mode = deal.PurchaseOrderNumber.StartsWith("WEB-", StringComparison.OrdinalIgnoreCase)
                ? OrderMode.B2C
                : OrderMode.B2B,
            Stage = deal.Stage,
            PurchaseDate = deal.PurchaseDate,
            CustomerName = deal.Contact is null
                ? deal.Company?.Name ?? "Storefront customer"
                : $"{deal.Contact.FirstName} {deal.Contact.LastName}".Trim(),
            CompanyName = deal.Company?.Name == RetailCompanyName ? null : deal.Company?.Name,
            Email = deal.Contact?.Email,
            Total = deal.Amount,
            IsStockDeducted = deal.IsStockDeducted,
            Notes = deal.Notes,
            Items = deal.Items.Select(item => new StoreOrderConfirmationLine
            {
                ItemCode = item.Product?.ItemCode ?? string.Empty,
                ProductName = item.Product?.Name ?? "Catalogue item",
                Quantity = item.Quantity,
                UnitPrice = item.UnitSalePrice
            }).ToList()
        };
    }

    private async Task<Company> GetOrCreateRetailCompanyAsync(CancellationToken ct)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Name == RetailCompanyName, ct);
        if (company is not null)
        {
            return company;
        }

        company = new Company
        {
            Name = RetailCompanyName,
            Industry = "Retail",
            Address = "Public storefront orders",
            CreatedAtUtc = DateTime.UtcNow
        };
        _context.Companies.Add(company);
        await _context.SaveChangesAsync(ct);
        return company;
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => ("Storefront", "Customer"),
            1 => (parts[0], "Customer"),
            _ => (parts[0], parts[1])
        };
    }

    // ---------------- Warehouse catalogue ----------------

    public async Task<IReadOnlyList<ProductGroup>> GetAllProductGroupsAsync(CancellationToken ct = default)
    {
        return await _context.ProductGroups
            .AsNoTracking()
            .OrderBy(g => g.GroupCode)
            .ToListAsync(ct);
    }

    public async Task<ProductGroup> CreateProductGroupAsync(ProductGroup group, CancellationToken ct = default)
    {
        await _context.ProductGroups.AddAsync(group, ct);
        await _context.SaveChangesAsync(ct);
        return group;
    }

    public async Task<ProductGroup?> UpdateProductGroupAsync(ProductGroup group, CancellationToken ct = default)
    {
        var existing = await _context.ProductGroups
            .FirstOrDefaultAsync(g => g.Id == group.Id, ct);
        if (existing is null)
        {
            return null;
        }

        existing.GroupCode = group.GroupCode;
        existing.Name = group.Name;
        await _context.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteProductGroupAsync(int id, CancellationToken ct = default)
    {
        var group = await _context.ProductGroups.FindAsync(new object[] { id }, ct);
        if (group is null || await _context.Products.AnyAsync(p => p.ProductGroupId == id, ct))
        {
            return false;
        }

        _context.ProductGroups.Remove(group);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<Product>> GetAllProductsAsync(CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductGroup)
            .Include(p => p.ReplacementProduct)
            .OrderBy(p => p.ItemCode)
            .ToListAsync(ct);
    }

    public async Task<Product?> GetProductByIdAsync(int id, CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.ProductGroup)
            .Include(p => p.ReplacementProduct)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<Product> CreateProductAsync(Product product, CancellationToken ct = default)
    {
        await _context.Products.AddAsync(product, ct);
        await _context.SaveChangesAsync(ct);
        return product;
    }

    public async Task<Product?> UpdateProductAsync(Product product, CancellationToken ct = default)
    {
        var existing = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == product.Id, ct);
        if (existing is null)
        {
            return null;
        }

        existing.ItemCode = product.ItemCode;
        existing.Name = product.Name;
        existing.ProductGroupId = product.ProductGroupId;
        existing.DefaultUnitCost = product.DefaultUnitCost;
        existing.DefaultSalePrice = product.DefaultSalePrice;
        existing.StockQuantity = product.StockQuantity;
        existing.FilterLifespanMonths = product.FilterLifespanMonths;
        existing.ReplacementProductId = product.ReplacementProductId;
        await _context.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteProductAsync(int id, CancellationToken ct = default)
    {
        var product = await _context.Products.FindAsync(new object[] { id }, ct);
        if (product is null ||
            await _context.DealItems.AnyAsync(i => i.ProductId == id, ct) ||
            await _context.CustomerFilterAssets.AnyAsync(
                a => a.DeviceProductId == id || a.ReplacementProductId == id, ct))
        {
            return false;
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    // ---------------- Item sales ledger ----------------

    public async Task<PagedResult<SalesRecordDto>> GetSalesRecordsPageAsync(
        string? search = null,
        int? companyId = null,
        int? productGroupId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = _context.DealItems
            .AsNoTracking()
            .AsSplitQuery()
            .Include(i => i.Deal)
                .ThenInclude(d => d.Company)
            .Include(i => i.Product)
                .ThenInclude(p => p.ProductGroup)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(i => i.Deal.CompanyId == companyId.Value);
        }

        if (productGroupId.HasValue)
        {
            query = query.Where(i => i.Product.ProductGroupId == productGroupId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var terms = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
            {
                query = query.Where(i =>
                    (i.Deal.PurchaseOrderNumber ?? string.Empty).Contains(term) ||
                    (i.Deal.Company != null && i.Deal.Company.Name.Contains(term)) ||
                    i.Product.ItemCode.Contains(term) ||
                    i.Product.Name.Contains(term) ||
                    (i.Product.ProductGroup != null && i.Product.ProductGroup.GroupCode.Contains(term)));
            }
        }

        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);
        var totalCount = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(i => i.Deal.PurchaseDate)
            .ThenByDescending(i => i.Id)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(ct);

        var items = rows.Select(i => new SalesRecordDto
        {
            DealItemId = i.Id,
            PurchaseOrderNumber = i.Deal.PurchaseOrderNumber,
            PurchaseDate = i.Deal.PurchaseDate,
            CompanyName = i.Deal.Company?.Name ?? "Unknown company",
            ProductItemCode = i.Product.ItemCode,
            ProductName = i.Product.Name,
            ProductGroupCode = i.Product.ProductGroup?.GroupCode ?? string.Empty,
            Quantity = i.Quantity,
            UnitCost = i.UnitCost,
            UnitSalePrice = i.UnitSalePrice,
            TotalCost = i.TotalCost,
            TotalSalePrice = i.TotalSalePrice
        }).ToList();

        return new PagedResult<SalesRecordDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    // ---------------- Activities ----------------

    public async Task<IReadOnlyList<Activity>> GetActivitiesByContactIdAsync(
        int contactId,
        CancellationToken ct = default)
    {
        return await _context.Activities
            .AsNoTracking()
            .Where(a => a.ContactId == contactId)
            .OrderBy(a => a.IsCompleted)
            .ThenBy(a => a.DueDate)
            .ToListAsync(ct);
    }

    public async Task<Activity> CreateActivityAsync(Activity activity, CancellationToken ct = default)
    {
        if (activity.CreatedAtUtc == default)
        {
            activity.CreatedAtUtc = DateTime.UtcNow;
        }

        await _context.Activities.AddAsync(activity, ct);
        await _context.SaveChangesAsync(ct);
        return activity;
    }

    public async Task<Activity?> ToggleActivityCompleteAsync(int id, CancellationToken ct = default)
    {
        var activity = await _context.Activities.FindAsync(new object[] { id }, ct);
        if (activity is null)
        {
            return null;
        }

        activity.IsCompleted = !activity.IsCompleted;
        await _context.SaveChangesAsync(ct);
        return activity;
    }

    public async Task<Activity?> UpdateActivityAsync(Activity activity, CancellationToken ct = default)
    {
        var existing = await _context.Activities.FindAsync(new object[] { activity.Id }, ct);
        if (existing is null)
        {
            return null;
        }

        existing.Subject = activity.Subject;
        existing.Type = activity.Type;
        existing.DueDate = activity.DueDate;
        existing.Notes = activity.Notes;
        existing.IsCompleted = activity.IsCompleted;
        existing.ContactId = activity.ContactId;

        await _context.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteActivityAsync(int id, CancellationToken ct = default)
    {
        var activity = await _context.Activities.FindAsync(new object[] { id }, ct);
        if (activity is null)
        {
            return false;
        }

        _context.Activities.Remove(activity);
        await _context.SaveChangesAsync(ct);
        return true;
    }

    // ---------------- Reports ----------------

    public async Task<SalesReportDto> GetSalesReportAsync(
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken ct = default)
    {
        // SQLite does not translate decimal aggregation reliably, so fetch the
        // filtered deals once and compute report metrics in memory.
        var deals = await _context.Deals
            .AsNoTracking()
            .Include(d => d.Company)
            .ToListAsync(ct);

        var filtered = deals.Where(d =>
                (!startDate.HasValue || d.CreatedAtUtc >= startDate.Value) &&
                (!endDate.HasValue || d.CreatedAtUtc <= endDate.Value))
            .ToList();

        var dealsByStage = Enum.GetValues<DealStage>().ToDictionary(stage => stage, _ => 0);
        foreach (var deal in filtered)
        {
            dealsByStage[deal.Stage]++;
        }

        var closedDeals = filtered
            .Where(d => d.Stage is DealStage.ClosedWon or DealStage.ClosedLost)
            .ToList();
        var wonDeals = filtered.Where(d => d.Stage == DealStage.ClosedWon).ToList();

        var winRate = closedDeals.Count == 0
            ? 0m
            : Math.Round((decimal)wonDeals.Count / closedDeals.Count * 100m, 1);

        var averageDealSize = filtered.Count == 0
            ? 0m
            : Math.Round(filtered.Average(d => d.Amount), 2);

        var totalPipelineValue = filtered
            .Where(d => d.Stage is not (DealStage.ClosedWon or DealStage.ClosedLost))
            .Sum(d => d.Amount);

        var totalWonRevenue = wonDeals.Sum(d => d.Amount);

        var revenueByStage = Enum.GetValues<DealStage>()
            .ToDictionary(stage => stage, stage => filtered.Where(d => d.Stage == stage).Sum(d => d.Amount));

        var periodStart = startDate ?? (filtered.Count > 0
            ? filtered.Min(d => d.CreatedAtUtc)
            : DateTime.UtcNow);
        var periodEnd = endDate ?? DateTime.UtcNow;

        var startMonth = new DateTime(periodStart.Year, periodStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var endMonth = new DateTime(periodEnd.Year, periodEnd.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var wonByMonth = wonDeals
            .GroupBy(d => new { d.CreatedAtUtc.Year, d.CreatedAtUtc.Month })
            .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.Sum(d => d.Amount));

        var monthlyRevenue = new List<MonthlyRevenueItemDto>();
        for (var cursor = startMonth; cursor <= endMonth; cursor = cursor.AddMonths(1))
        {
            wonByMonth.TryGetValue((cursor.Year, cursor.Month), out var amount);
            monthlyRevenue.Add(new MonthlyRevenueItemDto
            {
                Year = cursor.Year,
                Month = cursor.Month,
                Label = cursor.ToString("MMM yyyy"),
                Amount = amount
            });
        }

        var topCompanies = wonDeals
            .GroupBy(d => d.Company?.Name ?? "Unknown company")
            .Select(g => new TopCompanyRevenueDto
            {
                CompanyName = g.Key,
                Revenue = g.Sum(d => d.Amount)
            })
            .OrderByDescending(x => x.Revenue)
            .ThenBy(x => x.CompanyName)
            .Take(5)
            .ToList();

        return new SalesReportDto
        {
            WinRatePercentage = winRate,
            AverageDealSize = averageDealSize,
            TotalPipelineValue = totalPipelineValue,
            TotalWonRevenue = totalWonRevenue,
            DealsByStage = dealsByStage,
            ClosedWonCount = wonDeals.Count,
            ClosedLostCount = closedDeals.Count - wonDeals.Count,
            MonthlyRevenue = monthlyRevenue,
            RevenueByStage = revenueByStage,
            TopCompaniesByRevenue = topCompanies
        };
    }

    // ---------------- CSV import ----------------

    public async Task<CsvImportResult> ImportContactsFromCsvAsync(
        Stream csvStream,
        CancellationToken ct = default)
    {
        var result = new CsvImportResult();
        var records = ReadRecords(csvStream, result);
        if (records is null || records.Count == 0)
        {
            result.AddError("The selected file is empty.");
            return result;
        }

        var headerMap = BuildHeaderMap(records[0]);
        var missing = new[] { "FirstName", "LastName" }
            .Where(name => !headerMap.ContainsKey(name))
            .ToArray();
        if (missing.Length > 0)
        {
            result.AddError($"Missing required column(s): {string.Join(", ", missing)}");
            return result;
        }

        // Existing emails are compared case-insensitively; each email is only
        // imported once, even when it repeats inside the same file.
        var seenEmails = new HashSet<string>(StringComparer.Ordinal);
        var existingEmails = await _context.Contacts
            .AsNoTracking()
            .Where(c => c.Email != null && c.Email != string.Empty)
            .Select(c => c.Email!)
            .ToListAsync(ct);
        foreach (var email in existingEmails)
        {
            seenEmails.Add(NormalizeKey(email));
        }

        var companyIds = new Dictionary<string, int>(StringComparer.Ordinal);
        var existingCompanies = await _context.Companies
            .AsNoTracking()
            .Select(c => new { c.Id, c.Name })
            .ToListAsync(ct);
        foreach (var company in existingCompanies)
        {
            companyIds.TryAdd(NormalizeKey(company.Name), company.Id);
        }

        var newCompanies = new Dictionary<string, Company>(StringComparer.Ordinal);
        var now = DateTime.UtcNow;

        for (var i = 1; i < records.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var row = records[i];
            if (IsBlankRow(row))
            {
                continue;
            }

            result.TotalRows++;
            var rowNumber = i + 1;

            var firstName = Truncate(Field(row, headerMap, "FirstName")?.Trim(), 100) ?? string.Empty;
            var lastName = Truncate(Field(row, headerMap, "LastName")?.Trim(), 100) ?? string.Empty;
            if (firstName.Length == 0 || lastName.Length == 0)
            {
                result.MarkSkipped($"Row {rowNumber}: first name and last name are required.");
                continue;
            }

            var email = Truncate(Field(row, headerMap, "Email")?.Trim(), 256) ?? string.Empty;
            if (email.Length > 0)
            {
                if (!seenEmails.Add(NormalizeKey(email)))
                {
                    result.MarkSkipped($"Row {rowNumber}: duplicate email '{email}' was skipped.");
                    continue;
                }
            }

            var contact = new Contact
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email.Length == 0 ? null : email,
                Phone = Truncate(Field(row, headerMap, "Phone")?.Trim(), 50),
                JobTitle = Truncate(Field(row, headerMap, "JobTitle")?.Trim(), 100),
                CreatedAtUtc = now
            };

            var companyName = Truncate(Field(row, headerMap, "CompanyName")?.Trim(), 200);
            if (!string.IsNullOrEmpty(companyName))
            {
                var companyKey = NormalizeKey(companyName);
                if (newCompanies.TryGetValue(companyKey, out var pendingCompany))
                {
                    // Another row in this file already introduced the company.
                    contact.Company = pendingCompany;
                }
                else if (companyIds.TryGetValue(companyKey, out var existingCompanyId))
                {
                    contact.CompanyId = existingCompanyId;
                }
                else
                {
                    var createdCompany = new Company { Name = companyName, CreatedAtUtc = now };
                    _context.Companies.Add(createdCompany);
                    newCompanies.Add(companyKey, createdCompany);
                    // Let EF insert the company first and wire up the new FK.
                    contact.Company = createdCompany;
                }
            }

            _context.Contacts.Add(contact);
            result.MarkImported();
        }

        await _context.SaveChangesAsync(ct);
        return result;
    }

    public async Task<CsvImportResult> ImportCompaniesFromCsvAsync(
        Stream csvStream,
        CancellationToken ct = default)
    {
        var result = new CsvImportResult();
        var records = ReadRecords(csvStream, result);
        if (records is null || records.Count == 0)
        {
            result.AddError("The selected file is empty.");
            return result;
        }

        var headerMap = BuildHeaderMap(records[0]);
        if (!headerMap.ContainsKey("Name"))
        {
            result.AddError("Missing required column(s): Name");
            return result;
        }

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        var existingNames = await _context.Companies
            .AsNoTracking()
            .Select(c => c.Name)
            .ToListAsync(ct);
        foreach (var name in existingNames)
        {
            seenNames.Add(NormalizeKey(name));
        }

        var now = DateTime.UtcNow;

        for (var i = 1; i < records.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var row = records[i];
            if (IsBlankRow(row))
            {
                continue;
            }

            result.TotalRows++;
            var rowNumber = i + 1;

            var name = Truncate(Field(row, headerMap, "Name")?.Trim(), 200) ?? string.Empty;
            if (name.Length == 0)
            {
                result.MarkSkipped($"Row {rowNumber}: a company name is required.");
                continue;
            }

            if (!seenNames.Add(NormalizeKey(name)))
            {
                result.MarkSkipped($"Row {rowNumber}: company '{name}' already exists and was skipped.");
                continue;
            }

            _context.Companies.Add(new Company
            {
                Name = name,
                Industry = Truncate(Field(row, headerMap, "Industry")?.Trim(), 100),
                Website = Truncate(Field(row, headerMap, "Website")?.Trim(), 200),
                Phone = Truncate(Field(row, headerMap, "Phone")?.Trim(), 50),
                Address = Truncate(Field(row, headerMap, "Address")?.Trim(), 500),
                CreatedAtUtc = now
            });
            result.MarkImported();
        }

        await _context.SaveChangesAsync(ct);
        return result;
    }

    private static IReadOnlyList<string[]>? ReadRecords(Stream csvStream, CsvImportResult result)
    {
        try
        {
            // BOM detection keeps files saved by Excel readable.
            using var reader = new StreamReader(
                csvStream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);
            return CsvFormat.Parse(reader);
        }
        catch (Exception ex) when (ex is IOException or DecoderFallbackException)
        {
            result.AddError("The CSV file could not be read. Please check its encoding and try again.");
            return null;
        }
    }

    private static Dictionary<string, int> BuildHeaderMap(string[] header)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Length; i++)
        {
            var name = header[i].Trim().TrimStart('\uFEFF');
            if (name.Length > 0)
            {
                map.TryAdd(name, i);
            }
        }

        return map;
    }

    private static string? Field(string[] row, Dictionary<string, int> headerMap, string name) =>
        headerMap.TryGetValue(name, out var index) && index >= 0 && index < row.Length
            ? row[index]
            : null;

    private static bool IsBlankRow(string[] row) => row.All(f => string.IsNullOrWhiteSpace(f));

    private static string NormalizeKey(string value) => value.Trim().ToLowerInvariant();

    private static string? Truncate(string? value, int maxLength) =>
        value is null ? null : value.Length > maxLength ? value[..maxLength] : value;
}
