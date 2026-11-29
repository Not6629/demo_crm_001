#nullable enable

using DemoCrm.Models;
using DemoCrm.Models.DTOs;

namespace DemoCrm.Services;

/// <summary>
/// Business operations for the CRM dashboard and entity CRUD screens.
/// </summary>
public interface ICrmService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default);

    // Companies
    Task<IReadOnlyList<Company>> GetAllCompaniesAsync(string? search = null, CancellationToken ct = default);
    Task<PagedResult<Company>> GetCompaniesPageAsync(string? search = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<Company?> GetCompanyByIdAsync(int id, CancellationToken ct = default);
    Task<Company> CreateCompanyAsync(Company company, CancellationToken ct = default);
    Task<Company?> UpdateCompanyAsync(Company company, CancellationToken ct = default);
    Task<bool> DeleteCompanyAsync(int id, CancellationToken ct = default);

    // Contacts
    Task<IReadOnlyList<Contact>> GetAllContactsAsync(string? search = null, int? companyId = null, CancellationToken ct = default);
    Task<PagedResult<Contact>> GetContactsPageAsync(string? search = null, int? companyId = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<Contact?> GetContactByIdAsync(int id, CancellationToken ct = default);
    Task<Contact> CreateContactAsync(Contact contact, CancellationToken ct = default);
    Task<Contact?> UpdateContactAsync(Contact contact, CancellationToken ct = default);
    Task<bool> DeleteContactAsync(int id, CancellationToken ct = default);

    // Product groups
    Task<IReadOnlyList<ProductGroup>> GetAllProductGroupsAsync(CancellationToken ct = default);
    Task<ProductGroup> CreateProductGroupAsync(ProductGroup group, CancellationToken ct = default);
    Task<ProductGroup?> UpdateProductGroupAsync(ProductGroup group, CancellationToken ct = default);
    Task<bool> DeleteProductGroupAsync(int id, CancellationToken ct = default);

    // Warehouse products
    Task<IReadOnlyList<Product>> GetAllProductsAsync(CancellationToken ct = default);
    Task<Product?> GetProductByIdAsync(int id, CancellationToken ct = default);
    Task<Product> CreateProductAsync(Product product, CancellationToken ct = default);
    Task<Product?> UpdateProductAsync(Product product, CancellationToken ct = default);
    Task<bool> DeleteProductAsync(int id, CancellationToken ct = default);

    // Public storefront
    Task<IReadOnlyList<ProductGroup>> GetStorefrontCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetStorefrontProductsAsync(string? groupCode = null, CancellationToken ct = default);
    Task<Product?> GetStorefrontProductByItemCodeAsync(string itemCode, CancellationToken ct = default);
    Task<StoreOrderResult> PlaceStorefrontOrderAsync(StoreOrderRequest request, CancellationToken ct = default);
    Task<StoreOrderConfirmationDto?> GetStorefrontOrderAsync(string purchaseOrderNumber, CancellationToken ct = default);

    // Deals (purchase orders)
    Task<IReadOnlyList<Deal>> GetAllDealsAsync(CancellationToken ct = default);
    Task<string> GetNextPurchaseOrderNumberAsync(DateTime? purchaseDate = null, CancellationToken ct = default);
    Task<Deal> CreateDealAsync(Deal deal, CancellationToken ct = default);
    Task<Deal?> UpdateDealAsync(Deal deal, CancellationToken ct = default);
    Task<Deal?> UpdateDealStageAsync(int id, DealStage stage, CancellationToken ct = default);
    Task<bool> DeleteDealAsync(int id, CancellationToken ct = default);

    // Stale deal alerts
    Task<IReadOnlyList<Deal>> GetStaleDealsAsync(int staleDays = 7, CancellationToken ct = default);
    Task<bool> SnoozeOrTouchDealAsync(int dealId, CancellationToken ct = default);

    // Water filtration lifecycle
    Task<IReadOnlyList<CustomerFilterAsset>> GetDueFilterRenewalsAsync(int daysAhead = 30, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerFilterAsset>> GetFilterAssetsByCompanyIdAsync(int companyId, CancellationToken ct = default);
    Task<Deal?> CreateFilterRenewalDealAsync(int assetId, CancellationToken ct = default);

    // Item sales ledger
    Task<PagedResult<SalesRecordDto>> GetSalesRecordsPageAsync(
        string? search = null,
        int? companyId = null,
        int? productGroupId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    // Activities
    Task<IReadOnlyList<Activity>> GetActivitiesByContactIdAsync(int contactId, CancellationToken ct = default);
    Task<Activity> CreateActivityAsync(Activity activity, CancellationToken ct = default);
    Task<Activity?> UpdateActivityAsync(Activity activity, CancellationToken ct = default);
    Task<Activity?> ToggleActivityCompleteAsync(int id, CancellationToken ct = default);
    Task<bool> DeleteActivityAsync(int id, CancellationToken ct = default);

    // CSV import
    Task<CsvImportResult> ImportContactsFromCsvAsync(Stream csvStream, CancellationToken ct = default);
    Task<CsvImportResult> ImportCompaniesFromCsvAsync(Stream csvStream, CancellationToken ct = default);

    // Reports
    Task<SalesReportDto> GetSalesReportAsync(DateTime? startDate, DateTime? endDate, CancellationToken ct = default);
}
