using TradeFlow.Application.DTOs;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace TradeFlow.Infrastructure.Services
{
    /// <summary>
    /// Backing queries for the reports section.
    /// </summary>
    /// <remarks>
    /// Every one of these used to be written inline in a page's <c>@code</c> block, running against
    /// the page's own scoped <c>ApplicationDbContext</c>. That coupled the view to the schema and
    /// left the pages opening a second command on the shared context while a list load was still in
    /// flight. The queries themselves are unchanged.
    /// <para>
    /// Each method takes its own context from <c>IDbContextFactory</c>: reports are heavyweight,
    /// can be re-run from the Generate button, and never need the caller's tracked state, so
    /// sharing the scoped instance buys nothing and risks the "second operation" failure.
    /// </para>
    /// </remarks>
    public class ReportsService : IReportsService
    {
        private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
        private readonly ILogger<ReportsService> _logger;

        public ReportsService(
            IDbContextFactory<ApplicationDbContext> dbFactory,
            ILogger<ReportsService> logger)
        {
            _dbFactory = dbFactory;
            _logger = logger;
        }

        public async Task<SalesReportDataDto> GetSalesReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var orders = await read.SalesOrders
                .Where(o => o.OrderDate >= from && o.OrderDate < to)
                .AsNoTracking()
                .Select(o => new SalesReportOrderDto(
                    o.OrderNumber,
                    o.OrderDate,
                    o.Customer.CustomerName,
                    o.Status,
                    o.TotalAmount,
                    o.Items
                        .Select(i => new SalesReportOrderItemDto(i.Product.Name, i.Quantity, i.LineTotalPrice))
                        .ToList()))
                .ToListAsync();

            var invoices = await read.Invoices
                .Where(i => i.InvoiceType == InvoiceType.Sales && i.InvoiceDate >= from && i.InvoiceDate < to)
                .AsNoTracking()
                .Select(i => new SalesReportInvoiceDto(
                    i.CustomerId,
                    i.Customer == null ? "Unknown" : i.Customer.CustomerName,
                    i.InvoiceDate,
                    i.TotalAmount))
                .ToListAsync();

            var payments = await read.Payments
                .Where(p => p.PaymentType == PaymentType.Receipt
                            && p.Status == PaymentStatus.Completed
                            && p.PaymentDate >= from && p.PaymentDate < to)
                .AsNoTracking()
                .Select(p => new SalesReportPaymentDto(
                    p.CustomerId,
                    p.PaymentDate,
                    p.PaymentMethod,
                    p.Amount))
                .ToListAsync();

            return new SalesReportDataDto(orders, invoices, payments);
        }

        public async Task<InventoryReportDataDto> GetInventoryReportAsync(string reportType, Guid? warehouseId)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var stock = new List<InventoryStockRowDto>();
            var movements = new List<StockMovementReportRowDto>();
            var valuation = new List<InventoryValuationRowDto>();

            if (reportType == "StockLevel")
            {
                var query = read.Inventories.AsNoTracking();
                if (warehouseId.HasValue)
                    query = query.Where(i => i.WarehouseId == warehouseId.Value);

                stock = await query
                    .Select(i => new InventoryStockRowDto(
                        i.Product.Name,
                        i.Product.SKU,
                        i.Warehouse.Name,
                        i.Quantity,
                        i.ReservedQuantity,
                        i.Quantity - i.ReservedQuantity,
                        i.Quantity * i.Product.CostPrice))
                    .ToListAsync();
            }
            else if (reportType == "Movements")
            {
                var query = read.StockMovements.AsNoTracking();
                if (warehouseId.HasValue)
                    query = query.Where(m => m.ToWarehouseId == warehouseId.Value);

                movements = await query
                    .OrderByDescending(m => m.MovementDate)
                    .Take(200)
                    .Select(m => new StockMovementReportRowDto(
                        m.MovementDate,
                        m.Product.Name,
                        m.ToWarehouse.Name,
                        m.Type.ToString(),
                        m.Quantity,
                        m.Reference,
                        m.Notes))
                    .ToListAsync();
            }
            else
            {
                var query = read.Inventories.AsNoTracking();
                if (warehouseId.HasValue)
                    query = query.Where(i => i.WarehouseId == warehouseId.Value);

                valuation = await query
                    .GroupBy(i => new { i.ProductId, i.Product.Name, i.Product.SKU, i.Product.CostPrice })
                    .Select(g => new InventoryValuationRowDto(
                        g.Key.Name,
                        g.Key.SKU,
                        g.Sum(i => i.Quantity),
                        g.Key.CostPrice,
                        g.Sum(i => i.Quantity) * g.Key.CostPrice))
                    .OrderByDescending(v => v.TotalValue)
                    .ToListAsync();
            }

            return new InventoryReportDataDto(stock, movements, valuation);
        }

        public async Task<TaxReportDto> GetTaxReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var outputTax = await read.Invoices
                .Where(i => !i.IsDeleted && i.InvoiceDate >= from && i.InvoiceDate <= to)
                .SumAsync(i => i.TaxAmount);

            var inputTax = await read.PurchaseOrders
                .Where(p => !p.IsDeleted && p.PurchaseDate >= from && p.PurchaseDate <= to)
                .SumAsync(p => p.TaxAmount);

            var taxRates = await read.TaxRates
                .Where(t => !t.IsDeleted)
                .AsNoTracking()
                .Select(t => new TaxRateReportRowDto(t.Name, t.Rate))
                .ToListAsync();

            // Grouped in the database rather than materialising every invoice and purchase for the
            // window, which the page did to build the same monthly buckets.
            var monthlyInvoices = await read.Invoices
                .Where(i => !i.IsDeleted && i.InvoiceDate >= from && i.InvoiceDate <= to)
                .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Tax = g.Sum(i => i.TaxAmount) })
                .ToListAsync();

            var monthlyPurchases = await read.PurchaseOrders
                .Where(p => !p.IsDeleted && p.PurchaseDate >= from && p.PurchaseDate <= to)
                .GroupBy(p => new { p.PurchaseDate.Year, p.PurchaseDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Tax = g.Sum(p => p.TaxAmount) })
                .ToListAsync();

            var months = Enumerable.Range(0, (int)((to - from).TotalDays / 30) + 1)
                .Select(i => from.AddMonths(i))
                .Select(d => new DateTime(d.Year, d.Month, 1))
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            var periods = months
                .Select(m => new TaxPeriodRowDto(
                    m,
                    monthlyInvoices.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Tax),
                    monthlyPurchases.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Tax)))
                .ToList();

            return new TaxReportDto(outputTax, inputTax, outputTax - inputTax, taxRates, periods);
        }

        public async Task<List<InventoryCostingRowDto>> GetInventoryCostingRowsAsync()
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            return await read.Inventories
                .Where(i => i.Quantity > 0)
                .AsNoTracking()
                .GroupBy(i => new { i.ProductId, i.Product.Name, i.Product.SKU, i.Product.CostPrice })
                .Select(g => new InventoryCostingRowDto(
                    g.Key.ProductId,
                    g.Key.Name,
                    g.Key.SKU,
                    g.Sum(i => i.Quantity),
                    g.Key.CostPrice))
                .ToListAsync();
        }

        public async Task<List<ProductRevenueRowDto>> GetProductRevenueAsync()
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var rows = await read.SalesOrderItems
                .AsNoTracking()
                .GroupBy(i => new { i.ProductId, i.Product.Name, i.Product.SKU })
                .Select(g => new
                {
                    g.Key.ProductId,
                    g.Key.Name,
                    g.Key.SKU,
                    Revenue = g.Sum(i => i.LineTotalPrice),
                    Quantity = g.Sum(i => i.Quantity)
                })
                .OrderByDescending(x => x.Revenue)
                .ToListAsync();

            return rows
                .Select(x => new ProductRevenueRowDto(x.ProductId, x.Name, x.SKU, x.Revenue, x.Quantity))
                .ToList();
        }

        public async Task<List<DeadStockItemDto>> GetDeadStockAsync(int daysThreshold)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var inventories = await read.Inventories
                .Where(i => i.Quantity > 0)
                .AsNoTracking()
                .Select(i => new { i.ProductId, i.WarehouseId, ProductName = i.Product.Name, i.Product.SKU, WarehouseName = i.Warehouse.Name, i.Quantity, Value = i.Quantity * i.Product.CostPrice })
                .ToListAsync();

            var productIds = inventories.Select(i => i.ProductId).Distinct().ToList();

            var lastMovements = await read.StockMovements
                .Where(m => productIds.Contains(m.ProductId))
                .GroupBy(m => new { m.ProductId, m.ToWarehouseId })
                .Select(g => new { g.Key.ProductId, g.Key.ToWarehouseId, LastDate = g.Max(m => m.MovementDate) })
                .ToListAsync();

            // A product/warehouse pair with no movement row at all is treated as never having moved,
            // which the page signalled with a sentinel larger than any real age.
            var never = daysThreshold + 909;

            return inventories
                .Select(inv =>
                {
                    var lastDate = lastMovements
                        .FirstOrDefault(m => m.ProductId == inv.ProductId && m.ToWarehouseId == inv.WarehouseId)?.LastDate;
                    var days = lastDate.HasValue ? (int)(DateTime.UtcNow - lastDate.Value).TotalDays : never;
                    return new DeadStockItemDto(inv.ProductId, inv.ProductName, inv.SKU,
                        inv.WarehouseName, inv.Quantity, inv.Value, lastDate, days);
                })
                .Where(d => d.DaysSinceLastMovement >= daysThreshold)
                .OrderByDescending(d => d.DaysSinceLastMovement)
                .ToList();
        }

        // ────────────────────────────────────────────────────────────────────
        // Inventory reports
        // ────────────────────────────────────────────────────────────────────

        public async Task<List<StockReportRowDto>> GetStockReportAsync(Guid? warehouseId)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var query = read.Inventories.AsNoTracking().AsQueryable();
            if (warehouseId.HasValue)
                query = query.Where(i => i.WarehouseId == warehouseId.Value);

            return await query
                .OrderBy(i => i.Product.Name)
                .ThenBy(i => i.Warehouse.Name)
                .Select(i => new StockReportRowDto(
                    i.Product.Name,
                    i.Product.SKU ?? "",
                    i.Warehouse.Name,
                    i.Quantity,
                    i.ReservedQuantity,
                    i.Quantity - i.ReservedQuantity,
                    i.Product.CostPrice,
                    i.Quantity * i.Product.CostPrice))
                .ToListAsync();
        }

        public async Task<ProductLedgerDto?> GetProductLedgerAsync(Guid productId, DateTime? from, DateTime? to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var product = await read.Products.AsNoTracking()
                .Where(p => p.Id == productId)
                .Select(p => new { p.Id, p.Name, p.SKU, p.Unit, p.CostPrice, p.SellingPrice })
                .FirstOrDefaultAsync();
            if (product == null) return null;

            var currentStock = await read.Inventories.AsNoTracking()
                .Where(i => i.ProductId == productId)
                .SumAsync(i => (int?)i.Quantity) ?? 0;

            var movements = await read.StockMovements.AsNoTracking()
                .Where(m => m.ProductId == productId)
                .OrderBy(m => m.MovementDate)
                .Select(m => new
                {
                    m.Id,
                    m.MovementDate,
                    m.Type,
                    m.Reference,
                    m.Notes,
                    m.Quantity,
                    FromWarehouse = m.FromWarehouse != null ? m.FromWarehouse.Name : null,
                    ToWarehouse = m.ToWarehouse != null ? m.ToWarehouse.Name : null
                })
                .ToListAsync();

            // Movements are signed, so implied opening stock is current stock minus all movements.
            var impliedOpening = currentStock - movements.Sum(m => m.Quantity);
            var fromDate = from?.Date;
            var toExclusive = to?.Date.AddDays(1);

            var opening = impliedOpening + movements
                .Where(m => fromDate.HasValue && m.MovementDate < fromDate.Value)
                .Sum(m => m.Quantity);

            var window = movements
                .Where(m => (!fromDate.HasValue || m.MovementDate >= fromDate.Value)
                            && (!toExclusive.HasValue || m.MovementDate < toExclusive.Value))
                .ToList();

            var running = opening;
            var rows = new List<ProductLedgerRowDto>();
            foreach (var m in window)
            {
                running += m.Quantity;
                rows.Add(new ProductLedgerRowDto(m.Id, m.MovementDate, m.Type.ToString(),
                    m.Reference ?? "", m.Notes, m.FromWarehouse, m.ToWarehouse, m.Quantity, running));
            }

            return new ProductLedgerDto(product.Id, product.Name, product.SKU ?? "",
                product.Unit, product.CostPrice, product.SellingPrice, opening, running, rows);
        }

        public async Task<DailyPurchaseReportDto> GetDailyPurchaseReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var orders = await read.PurchaseOrders.AsNoTracking()
                .Where(o => o.PurchaseDate >= fromDate && o.PurchaseDate < toExclusive
                            && o.Status != PurchaseOrderStatus.Cancelled)
                .OrderByDescending(o => o.PurchaseDate)
                .Select(o => new PurchaseReportDetailDto(
                    o.Id, o.OrderNumber, o.PurchaseDate, o.Supplier.SupplierName, o.Status,
                    o.Items.Sum(i => i.Quantity), o.SubTotal, o.TaxAmount, o.TotalAmount,
                    o.PaidAmount, o.DueAmount))
                .ToListAsync();

            var daily = orders
                .GroupBy(o => o.PurchaseDate.Date)
                .Select(g => new DailyPurchaseSummaryDto(g.Key, g.Count(),
                    g.Sum(o => o.TotalQuantity), g.Sum(o => o.SubTotal), g.Sum(o => o.TaxAmount),
                    g.Sum(o => o.TotalAmount), g.Sum(o => o.PaidAmount), g.Sum(o => o.DueAmount)))
                .OrderBy(d => d.Date)
                .ToList();

            return new DailyPurchaseReportDto(daily, orders,
                orders.Sum(o => o.TotalQuantity), orders.Sum(o => o.TotalAmount),
                orders.Sum(o => o.PaidAmount), orders.Sum(o => o.DueAmount));
        }

        public async Task<DailySalesReportDto> GetDailySalesReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var orders = await read.SalesOrders.AsNoTracking()
                .Where(o => o.OrderDate >= fromDate && o.OrderDate < toExclusive
                            && o.Status != OrderStatus.Cancelled)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new SalesReportDetailDto(
                    o.Id, o.OrderNumber, o.OrderDate, o.Customer.CustomerName, o.Status,
                    o.Items.Sum(i => i.Quantity), o.SubTotal, o.TaxAmount, o.TotalAmount,
                    o.PaidAmount, o.DueAmount))
                .ToListAsync();

            var daily = orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailySalesSummaryDto(g.Key, g.Count(),
                    g.Sum(o => o.TotalQuantity), g.Sum(o => o.SubTotal), g.Sum(o => o.TaxAmount),
                    g.Sum(o => o.TotalAmount), g.Sum(o => o.PaidAmount), g.Sum(o => o.DueAmount)))
                .OrderBy(d => d.Date)
                .ToList();

            return new DailySalesReportDto(daily, orders,
                orders.Sum(o => o.TotalQuantity), orders.Sum(o => o.TotalAmount),
                orders.Sum(o => o.PaidAmount), orders.Sum(o => o.DueAmount));
        }

        public async Task<StoreChangeReportDto> GetStoreChangeReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var rows = await read.StockTransfers.AsNoTracking()
                .Where(t => t.TransferDate >= fromDate && t.TransferDate < toExclusive
                            && t.Status != StockTransferStatus.Cancelled)
                .OrderByDescending(t => t.TransferDate)
                .Select(t => new StoreChangeRowDto(
                    t.Id, t.TransferNumber, t.TransferDate,
                    t.FromWarehouse.Name,
                    t.ToWarehouse != null ? t.ToWarehouse.Name : null,
                    t.ToBranch != null ? t.ToBranch.Name : null,
                    t.Items.Count, t.Items.Sum(i => i.Quantity), t.Status, t.Notes))
                .ToListAsync();

            return new StoreChangeReportDto(rows, rows.Count, rows.Sum(r => r.TotalQuantity));
        }

        public async Task<List<PartyDetailRowDto>> GetPartyDetailsAsync(string? partyType)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var rows = new List<PartyDetailRowDto>();
            var includeCustomers = string.IsNullOrWhiteSpace(partyType) || partyType == "All" || partyType == "Customer";
            var includeSuppliers = string.IsNullOrWhiteSpace(partyType) || partyType == "All" || partyType == "Supplier";

            if (includeCustomers)
            {
                var customers = await read.Customers.AsNoTracking()
                    .Select(c => new PartyDetailRowDto(c.Id, c.CustomerName, "Customer",
                        c.ContactPersonName,
                        c.CustomerPhone ?? c.ContactPersonPhone,
                        c.CustomerEmail ?? c.ContactPersonEmail,
                        c.Address, c.City, c.State, c.Country, c.PaymentTerms, c.IsActive))
                    .ToListAsync();
                rows.AddRange(customers);
            }

            if (includeSuppliers)
            {
                var suppliers = await read.Suppliers.AsNoTracking()
                    .Select(s => new PartyDetailRowDto(s.Id, s.SupplierName, "Supplier",
                        s.ContactPersonName,
                        s.SupplierPhone ?? s.ContactPersonPhone,
                        s.SupplierEmail ?? s.ContactPersonEmail,
                        s.Address, s.City, s.State, s.Country, s.PaymentTerms, s.IsActive))
                    .ToListAsync();
                rows.AddRange(suppliers);
            }

            return rows
                .OrderBy(r => r.PartyType)
                .ThenBy(r => r.Name)
                .ToList();
        }

        public async Task<List<InventoryMonitoringRowDto>> GetInventoryMonitoringAsync()
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var products = await read.Products.AsNoTracking()
                .Select(p => new { p.Id, p.Name, p.SKU, p.ReorderStockLevel })
                .ToListAsync();

            var stock = await read.Inventories.AsNoTracking()
                .GroupBy(i => i.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    OnHand = g.Sum(i => i.Quantity),
                    Reserved = g.Sum(i => i.ReservedQuantity)
                })
                .ToListAsync();
            var stockMap = stock.ToDictionary(s => s.ProductId);

            return products
                .Select(p =>
                {
                    var s = stockMap.GetValueOrDefault(p.Id);
                    var onHand = s?.OnHand ?? 0;
                    var reserved = s?.Reserved ?? 0;
                    var available = onHand - reserved;
                    var reorder = p.ReorderStockLevel;
                    var status = available <= 0 ? "Out of Stock"
                        : reorder > 0 && available <= reorder ? "Low Stock" : "OK";
                    return new InventoryMonitoringRowDto(p.Id, p.Name, p.SKU ?? "", onHand,
                        reserved, available, reorder, Math.Max(0, reorder - available), status);
                })
                .OrderBy(r => r.Status == "Out of Stock" ? 0 : r.Status == "Low Stock" ? 1 : 2)
                .ThenBy(r => r.ProductName)
                .ToList();
        }

        public async Task<CustomerDueAdvanceReportDto> GetCustomerDueAdvanceReportAsync()
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            var customers = await read.Customers.AsNoTracking()
                .Select(c => new { c.Id, c.CustomerName, c.CustomerPhone })
                .ToListAsync();

            var invoices = await read.Invoices.AsNoTracking()
                .Where(i => i.InvoiceType == InvoiceType.Sales && i.CustomerId != null
                            && i.Status != InvoiceStatus.Cancelled)
                .Select(i => new { CustomerId = i.CustomerId!.Value, i.TotalAmount, i.PaidAmount })
                .ToListAsync();

            var receipts = await read.Payments.AsNoTracking()
                .Where(p => p.PaymentType == PaymentType.Receipt
                            && p.Status == PaymentStatus.Completed && p.CustomerId != null)
                .Select(p => new { CustomerId = p.CustomerId!.Value, p.Amount, IsDirect = p.InvoiceId == null })
                .ToListAsync();

            var invoiceTotals = invoices
                .GroupBy(i => i.CustomerId)
                .ToDictionary(g => g.Key, g => new
                {
                    Invoiced = g.Sum(x => x.TotalAmount),
                    Due = g.Sum(x => Math.Max(0, x.TotalAmount - x.PaidAmount))
                });
            var receiptTotals = receipts
                .GroupBy(p => p.CustomerId)
                .ToDictionary(g => g.Key, g => new
                {
                    Received = g.Sum(x => x.Amount),
                    Advance = g.Where(x => x.IsDirect).Sum(x => x.Amount)
                });

            var rows = new List<CustomerDueAdvanceRowDto>();
            foreach (var c in customers)
            {
                var inv = invoiceTotals.GetValueOrDefault(c.Id);
                var rec = receiptTotals.GetValueOrDefault(c.Id);
                var due = inv?.Due ?? 0m;
                var advance = rec?.Advance ?? 0m;
                if (due <= 0 && advance <= 0) continue;
                rows.Add(new CustomerDueAdvanceRowDto(c.Id, c.CustomerName, c.CustomerPhone,
                    inv?.Invoiced ?? 0m, rec?.Received ?? 0m, due, advance));
            }

            rows = rows.OrderByDescending(r => r.Due).ThenByDescending(r => r.Advance).ToList();
            return new CustomerDueAdvanceReportDto(rows, rows.Sum(r => r.Due), rows.Sum(r => r.Advance));
        }

        public async Task<FastSlowSaleReportDto> GetFastSlowSaleReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var products = await read.Products.AsNoTracking()
                .Select(p => new { p.Id, p.Name, p.SKU, p.CostPrice })
                .ToListAsync();

            var sales = await read.SalesOrderItems.AsNoTracking()
                .Where(i => i.SalesOrder.OrderDate >= fromDate && i.SalesOrder.OrderDate < toExclusive
                            && i.SalesOrder.Status != OrderStatus.Cancelled)
                .GroupBy(i => i.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Units = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.LineTotalPrice)
                })
                .ToListAsync();
            var salesMap = sales.ToDictionary(s => s.ProductId);

            var rows = products.Select(p =>
                {
                    var s = salesMap.GetValueOrDefault(p.Id);
                    var units = s?.Units ?? 0;
                    var revenue = s?.Revenue ?? 0m;
                    var costValue = units * p.CostPrice;
                    return new ProductSalesRankDto(p.Id, p.Name, p.SKU ?? "", units, revenue,
                        costValue, revenue - costValue);
                })
                .OrderByDescending(r => r.UnitsSold)
                .ThenByDescending(r => r.Revenue)
                .ToList();

            return new FastSlowSaleReportDto(rows);
        }

        // ────────────────────────────────────────────────────────────────────
        // Account reports
        // ────────────────────────────────────────────────────────────────────

        public async Task<List<CashBookAccountDto>> GetCashAccountsAsync()
        {
            await using var read = await _dbFactory.CreateDbContextAsync();

            return await read.ChartOfAccounts.AsNoTracking()
                .Where(a => a.Code.StartsWith("10"))
                .OrderBy(a => a.Code)
                .Select(a => new CashBookAccountDto(a.Id, a.Code, a.Name))
                .ToListAsync();
        }

        public async Task<CashBookDto> GetCashBookAsync(Guid? accountId, DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var accounts = await read.ChartOfAccounts.AsNoTracking()
                .Where(a => a.Code.StartsWith("10"))
                .Select(a => new { a.Id, a.Code, a.Name })
                .ToListAsync();

            if (accountId.HasValue)
                accounts = accounts.Where(a => a.Id == accountId.Value).ToList();

            var accountIds = accounts.Select(a => a.Id).ToList();
            var accountName = accountId.HasValue
                ? accounts.FirstOrDefault()?.Name ?? "Cash/Bank Account"
                : "All Cash & Bank Accounts";

            if (accountIds.Count == 0)
                return new CashBookDto(accountId, accountName, fromDate, to.Date, 0, 0, 0, 0, new());

            var opening = await read.JournalEntryLines.AsNoTracking()
                .Where(l => l.JournalEntry.Status == JournalStatus.Posted
                            && accountIds.Contains(l.ChartOfAccountId)
                            && l.JournalEntry.EntryDate < fromDate)
                .SumAsync(l => (decimal?)(l.Debit - l.Credit)) ?? 0m;

            var raw = await read.JournalEntryLines.AsNoTracking()
                .Where(l => l.JournalEntry.Status == JournalStatus.Posted
                            && accountIds.Contains(l.ChartOfAccountId)
                            && l.JournalEntry.EntryDate >= fromDate
                            && l.JournalEntry.EntryDate < toExclusive)
                .OrderBy(l => l.JournalEntry.EntryDate)
                .ThenBy(l => l.JournalEntry.JournalNo)
                .Select(l => new
                {
                    l.Id,
                    Date = l.JournalEntry.EntryDate,
                    JournalNo = l.JournalEntry.JournalNo,
                    AccountCode = l.ChartOfAccount.Code,
                    AccountName = l.ChartOfAccount.Name,
                    Description = l.Description ?? l.JournalEntry.Description,
                    l.Debit,
                    l.Credit
                })
                .ToListAsync();

            var running = opening;
            var lines = new List<CashBookLineDto>();
            foreach (var l in raw)
            {
                running += l.Debit - l.Credit;
                lines.Add(new CashBookLineDto(l.Id, l.Date, l.JournalNo, l.AccountCode,
                    l.AccountName, l.Description, l.Debit, l.Credit, running));
            }

            var receiptsTotal = lines.Sum(l => l.Debit);
            var paymentsTotal = lines.Sum(l => l.Credit);
            return new CashBookDto(accountId, accountName, fromDate, to.Date, opening,
                receiptsTotal, paymentsTotal, opening + receiptsTotal - paymentsTotal, lines);
        }

        public async Task<LedgerBookDto> GetLedgerBookAsync(DateTime? from, DateTime? to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from?.Date;
            var toExclusive = to?.Date.AddDays(1);

            var accounts = await read.ChartOfAccounts.AsNoTracking()
                .Select(a => new { a.Id, a.Code, a.Name, a.AccountType })
                .ToListAsync();

            var openingMap = new Dictionary<Guid, decimal>();
            if (fromDate.HasValue)
            {
                var openingRows = await read.JournalEntryLines.AsNoTracking()
                    .Where(l => l.JournalEntry.Status == JournalStatus.Posted
                                && l.JournalEntry.EntryDate < fromDate.Value)
                    .GroupBy(l => l.ChartOfAccountId)
                    .Select(g => new
                    {
                        AccountId = g.Key,
                        Debit = g.Sum(l => l.Debit),
                        Credit = g.Sum(l => l.Credit)
                    })
                    .ToListAsync();
                foreach (var row in openingRows)
                    openingMap[row.AccountId] = row.Debit - row.Credit;
            }

            var activityQuery = read.JournalEntryLines.AsNoTracking()
                .Where(l => l.JournalEntry.Status == JournalStatus.Posted);
            if (fromDate.HasValue)
                activityQuery = activityQuery.Where(l => l.JournalEntry.EntryDate >= fromDate.Value);
            if (toExclusive.HasValue)
                activityQuery = activityQuery.Where(l => l.JournalEntry.EntryDate < toExclusive.Value);

            var activityRows = await activityQuery
                .GroupBy(l => l.ChartOfAccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    Debit = g.Sum(l => l.Debit),
                    Credit = g.Sum(l => l.Credit)
                })
                .ToListAsync();
            var activityMap = activityRows.ToDictionary(a => a.AccountId);

            var rows = new List<LedgerBookRowDto>();
            foreach (var a in accounts)
            {
                var opening = openingMap.GetValueOrDefault(a.Id, 0m);
                var activity = activityMap.GetValueOrDefault(a.Id);
                var debit = activity?.Debit ?? 0m;
                var credit = activity?.Credit ?? 0m;
                if (opening == 0 && debit == 0 && credit == 0) continue;
                rows.Add(new LedgerBookRowDto(a.Id, a.Code, a.Name, a.AccountType,
                    opening, debit, credit, opening + debit - credit));
            }

            return new LedgerBookDto(from, to, rows.OrderBy(r => r.AccountCode).ToList());
        }

        public async Task<CashDueSaleReportDto> GetCashDueSaleReportAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var orders = await read.SalesOrders.AsNoTracking()
                .Where(o => o.OrderDate >= fromDate && o.OrderDate < toExclusive
                            && o.Status != OrderStatus.Cancelled)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    o.Id,
                    o.OrderNumber,
                    o.OrderDate,
                    CustomerName = o.Customer.CustomerName,
                    o.TotalAmount,
                    o.PaidAmount,
                    o.Status
                })
                .ToListAsync();

            var rows = orders.Select(o =>
            {
                var due = Math.Max(0, o.TotalAmount - o.PaidAmount);
                return new CashDueSaleRowDto(o.Id, o.OrderNumber, o.OrderDate, o.CustomerName,
                    due <= 0 ? "Cash" : "Due", o.TotalAmount, o.PaidAmount, due, o.Status);
            }).ToList();

            return new CashDueSaleReportDto(rows,
                rows.Where(r => r.SaleType == "Cash").Sum(r => r.TotalAmount),
                rows.Where(r => r.SaleType == "Due").Sum(r => r.TotalAmount),
                rows.Sum(r => r.TotalAmount),
                rows.Sum(r => r.PaidAmount),
                rows.Sum(r => r.DueAmount));
        }

        public async Task<List<SundryDebtorRowDto>> GetSundryDebtorsAsync(DateTime asOfDate)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var cutoff = asOfDate.Date.AddDays(1);

            var invoices = await read.Invoices.AsNoTracking()
                .Where(i => i.InvoiceType == InvoiceType.Sales && i.CustomerId != null
                            && i.Status != InvoiceStatus.Cancelled && i.InvoiceDate < cutoff)
                .Select(i => new
                {
                    CustomerId = i.CustomerId!.Value,
                    i.Customer!.CustomerName,
                    i.Customer.CustomerPhone,
                    i.Customer.CustomerEmail,
                    i.Customer.Address,
                    i.TotalAmount,
                    i.PaidAmount
                })
                .ToListAsync();

            return invoices
                .Where(i => i.TotalAmount - i.PaidAmount > 0)
                .GroupBy(i => new { i.CustomerId, i.CustomerName, i.CustomerPhone, i.CustomerEmail, i.Address })
                .Select(g =>
                {
                    var invoiced = g.Sum(i => i.TotalAmount);
                    var paid = g.Sum(i => i.PaidAmount);
                    return new SundryDebtorRowDto(g.Key.CustomerId, g.Key.CustomerName,
                        g.Key.CustomerPhone, g.Key.CustomerEmail, g.Key.Address, g.Count(),
                        invoiced, paid, invoiced - paid);
                })
                .OrderByDescending(r => r.Outstanding)
                .ToList();
        }

        public async Task<List<SundryCreditorRowDto>> GetSundryCreditorsAsync(DateTime asOfDate)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var cutoff = asOfDate.Date.AddDays(1);

            var invoices = await read.Invoices.AsNoTracking()
                .Where(i => i.InvoiceType == InvoiceType.Purchase && i.SupplierId != null
                            && i.Status != InvoiceStatus.Cancelled && i.InvoiceDate < cutoff)
                .Select(i => new
                {
                    SupplierId = i.SupplierId!.Value,
                    i.Supplier!.SupplierName,
                    i.Supplier.SupplierPhone,
                    i.Supplier.SupplierEmail,
                    i.Supplier.Address,
                    i.TotalAmount,
                    i.PaidAmount
                })
                .ToListAsync();

            return invoices
                .Where(i => i.TotalAmount - i.PaidAmount > 0)
                .GroupBy(i => new { i.SupplierId, i.SupplierName, i.SupplierPhone, i.SupplierEmail, i.Address })
                .Select(g =>
                {
                    var billed = g.Sum(i => i.TotalAmount);
                    var paid = g.Sum(i => i.PaidAmount);
                    return new SundryCreditorRowDto(g.Key.SupplierId, g.Key.SupplierName,
                        g.Key.SupplierPhone, g.Key.SupplierEmail, g.Key.Address, g.Count(),
                        billed, paid, billed - paid);
                })
                .OrderByDescending(r => r.Outstanding)
                .ToList();
        }

        public async Task<DailyTradingStatementDto> GetDailyTradingStatementAsync(DateTime from, DateTime to)
        {
            await using var read = await _dbFactory.CreateDbContextAsync();
            var fromDate = from.Date;
            var toExclusive = to.Date.AddDays(1);

            var salesRows = await read.SalesOrders.AsNoTracking()
                .Where(o => o.OrderDate >= fromDate && o.OrderDate < toExclusive
                            && o.Status != OrderStatus.Cancelled)
                .Select(o => new { Date = o.OrderDate.Date, o.TotalAmount })
                .ToListAsync();

            // Cost of sales is computed from the order lines' quantity and product cost price.
            var cogsRows = await read.SalesOrderItems.AsNoTracking()
                .Where(i => i.SalesOrder.OrderDate >= fromDate && i.SalesOrder.OrderDate < toExclusive
                            && i.SalesOrder.Status != OrderStatus.Cancelled)
                .Select(i => new
                {
                    Date = i.SalesOrder.OrderDate.Date,
                    Cost = (decimal)i.Quantity * i.Product.CostPrice
                })
                .ToListAsync();

            var purchaseRows = await read.PurchaseOrders.AsNoTracking()
                .Where(o => o.PurchaseDate >= fromDate && o.PurchaseDate < toExclusive
                            && o.Status != PurchaseOrderStatus.Cancelled)
                .Select(o => new { Date = o.PurchaseDate.Date, o.TotalAmount })
                .ToListAsync();

            var salesReturnRows = await read.SalesReturns.AsNoTracking()
                .Where(r => r.CreatedAt >= fromDate && r.CreatedAt < toExclusive
                            && r.Status != SalesReturnStatus.Cancelled)
                .Select(r => new { Date = r.CreatedAt.Date, r.TotalAmount })
                .ToListAsync();

            var purchaseReturnRows = await read.PurchaseReturns.AsNoTracking()
                .Where(r => r.CreatedAt >= fromDate && r.CreatedAt < toExclusive
                            && r.Status != PurchaseReturnStatus.Cancelled)
                .Select(r => new { Date = r.CreatedAt.Date, r.TotalAmount })
                .ToListAsync();

            var expenseRows = await read.Expenses.AsNoTracking()
                .Where(e => e.ExpenseDate >= fromDate && e.ExpenseDate < toExclusive && e.IsPosted)
                .Select(e => new { Date = e.ExpenseDate.Date, e.Amount })
                .ToListAsync();

            var activityDates = salesRows.Select(x => x.Date)
                .Concat(cogsRows.Select(x => x.Date))
                .Concat(purchaseRows.Select(x => x.Date))
                .Concat(salesReturnRows.Select(x => x.Date))
                .Concat(purchaseReturnRows.Select(x => x.Date))
                .Concat(expenseRows.Select(x => x.Date))
                .Distinct()
                .ToList();

            var totalDays = (int)(to.Date - fromDate).TotalDays + 1;
            var dates = totalDays <= 366
                ? Enumerable.Range(0, Math.Max(0, totalDays)).Select(i => fromDate.AddDays(i)).ToList()
                : activityDates.OrderBy(d => d).ToList();

            var salesByDate = salesRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));
            var cogsByDate = cogsRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));
            var purchaseByDate = purchaseRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));
            var salesReturnByDate = salesReturnRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));
            var purchaseReturnByDate = purchaseReturnRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));
            var expenseByDate = expenseRows.GroupBy(x => x.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            var rows = new List<DailyTradingRowDto>();
            foreach (var d in dates)
            {
                var sales = salesByDate.GetValueOrDefault(d, 0m);
                var cogs = cogsByDate.GetValueOrDefault(d, 0m);
                var salesReturns = salesReturnByDate.GetValueOrDefault(d, 0m);
                var netSales = sales - salesReturns;
                var purchases = purchaseByDate.GetValueOrDefault(d, 0m);
                var purchaseReturns = purchaseReturnByDate.GetValueOrDefault(d, 0m);
                var expenses = expenseByDate.GetValueOrDefault(d, 0m);
                var grossProfit = netSales - cogs;
                rows.Add(new DailyTradingRowDto(d, sales, salesReturns, netSales, purchases,
                    purchaseReturns, cogs, grossProfit, expenses, grossProfit - expenses));
            }

            return new DailyTradingStatementDto(fromDate, to.Date, rows,
                rows.Sum(r => r.Sales), rows.Sum(r => r.NetSales), rows.Sum(r => r.CostOfGoods),
                rows.Sum(r => r.GrossProfit), rows.Sum(r => r.Expenses), rows.Sum(r => r.NetProfit));
        }
    }
}