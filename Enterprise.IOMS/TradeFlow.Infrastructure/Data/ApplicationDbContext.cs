using System.Text.Json;
using TradeFlow.Domain.Entities;
using TradeFlow.Shared.Constants;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TradeFlow.Infrastructure.Services;

namespace TradeFlow.Infrastructure.Data
{

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        private readonly ITenantProvider _tenantProvider;
        private Guid? _tenantId;
        private string? _userId;
        private bool _userIdResolved;

        public bool DisableAuditLogging { get; set; }

        /// <summary>
        /// The caller's tenant, resolved on first use rather than in the constructor.
        /// </summary>
        /// <remarks>
        /// The Identity sign-in pages construct a <c>UserStore</c>, and therefore this context, while
        /// the visitor is still anonymous. Resolving the tenant in the constructor made
        /// <c>GetTenantId</c> throw on <c>/Account/Login</c>, which returned a 500 and locked every
        /// user out of the application. Deferring the lookup means constructing the context is safe
        /// and only a query or a save, which genuinely need a tenant, triggers the fail-closed path.
        /// </remarks>
        private  Guid CurrentTenantId => _tenantId ??=_tenantProvider.GetTenantId().Result;

        private string? CurrentUserId
        {
            get
            {
                if (!_userIdResolved)
                {
                    _userId = _tenantProvider.GetUserId().Result;
                    _userIdResolved = true;
                }

                return _userId;
            }
        }



        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantProvider tenantProvider)
            : base(options)
        {
            _tenantProvider = tenantProvider;
        }

        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        // Core
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Warehouse> Warehouses => Set<Warehouse>();
        public DbSet<Inventory> Inventories => Set<Inventory>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();
        public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
        public DbSet<UoMConversion> UoMConversions => Set<UoMConversion>();
        public DbSet<ProductSerial> ProductSerials => Set<ProductSerial>();

        // Orders
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
        public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
        public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
        public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();

        // Quotations
        public DbSet<SalesQuote> SalesQuotes => Set<SalesQuote>();
        public DbSet<SalesQuoteItem> SalesQuoteItems => Set<SalesQuoteItem>();
        public DbSet<RfqRequest> RfqRequests => Set<RfqRequest>();
        public DbSet<RfqItem> RfqItems => Set<RfqItem>();
        public DbSet<RfqSupplierResponse> RfqSupplierResponses => Set<RfqSupplierResponse>();

        // Pricing & Tax
        public DbSet<PriceList> PriceLists => Set<PriceList>();
        public DbSet<PriceListItem> PriceListItems => Set<PriceListItem>();
        public DbSet<Discount> Discounts => Set<Discount>();
        public DbSet<TaxRate> TaxRates => Set<TaxRate>();
        public DbSet<TaxJurisdiction> TaxJurisdictions => Set<TaxJurisdiction>();
        public DbSet<TaxExemption> TaxExemptions => Set<TaxExemption>();
        public DbSet<Currency> Currencies => Set<Currency>();
        public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

        // Accounting
        public DbSet<ChartOfAccount> ChartOfAccounts => Set<ChartOfAccount>();
        public DbSet<AccountMapping> AccountMappings => Set<AccountMapping>();
        public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();
        public DbSet<Expense> Expenses => Set<Expense>();
        public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
        public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
        public DbSet<Invoice> Invoices => Set<Invoice>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<CreditNote> CreditNotes => Set<CreditNote>();
        public DbSet<DebitNote> DebitNotes => Set<DebitNote>();
        public DbSet<BankStatement> BankStatements => Set<BankStatement>();
        public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();

        // Shipping & Logistics
        public DbSet<DeliveryNote> DeliveryNotes => Set<DeliveryNote>();
        public DbSet<Shipment> Shipments => Set<Shipment>();

        // Stocktake
        public DbSet<Stocktake> Stocktakes => Set<Stocktake>();
        public DbSet<StocktakeItem> StocktakeItems => Set<StocktakeItem>();

        // Stock Transfers (batch headers + lines referencing Inventories)
        public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
        public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();

        // Returns
        public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
        public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();
        public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
        public DbSet<SalesReturnItem> SalesReturnItems => Set<SalesReturnItem>();

        // Kitting
        public DbSet<Kit> Kits => Set<Kit>();
        public DbSet<KitComponent> KitComponents => Set<KitComponent>();

        // Landed Cost
        public DbSet<LandedCostComponent> LandedCostComponents => Set<LandedCostComponent>();
        public DbSet<LandedCostAllocation> LandedCostAllocations => Set<LandedCostAllocation>();

        // Workflow & Approvals
        public DbSet<ApprovalWorkflowRule> ApprovalWorkflowRules => Set<ApprovalWorkflowRule>();
        public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
        public DbSet<ApprovalRequestStep> ApprovalRequestSteps => Set<ApprovalRequestStep>();

        // Documents & Notifications
        public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
        public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
        public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

        // Webhooks
        public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
        public DbSet<WebhookDeliveryLog> WebhookDeliveryLogs => Set<WebhookDeliveryLog>();

        // Custom Fields
        public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
        public DbSet<CustomFieldValue> CustomFieldValues => Set<CustomFieldValue>();

        // GDPR & Archival
        public DbSet<DataSubjectRequest> DataSubjectRequests => Set<DataSubjectRequest>();
        public DbSet<ArchivalPolicy> ArchivalPolicies => Set<ArchivalPolicy>();

        // Scheduled Reports
        public DbSet<ScheduledReport> ScheduledReports => Set<ScheduledReport>();

        // Audit
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Tenant>(entity =>
            {
                entity.HasKey(tenant => tenant.Id);
                entity.Property(tenant => tenant.CompanyName).HasMaxLength(200).IsRequired();
                entity.Property(tenant => tenant.CompanyCode).HasMaxLength(20).IsRequired();
                entity.HasIndex(tenant => tenant.CompanyCode).IsUnique();

                entity.Property(tenant => tenant.LegalName).HasMaxLength(200);
                entity.Property(tenant => tenant.LogoUrl).HasMaxLength(2048);
                entity.Property(tenant => tenant.Industry).HasMaxLength(100);
                entity.Property(tenant => tenant.Website).HasMaxLength(255);
                entity.Property(tenant => tenant.PrimaryContactEmail).HasMaxLength(256);
                entity.Property(tenant => tenant.PrimaryContactPhone).HasMaxLength(32);
                entity.Property(tenant => tenant.BillingEmail).HasMaxLength(256);
                entity.Property(tenant => tenant.Address).HasMaxLength(255);
                entity.Property(tenant => tenant.City).HasMaxLength(100);
                entity.Property(tenant => tenant.State).HasMaxLength(100);
                entity.Property(tenant => tenant.Country).HasMaxLength(100);
                entity.Property(tenant => tenant.DefaultCurrencyCode).HasMaxLength(3).IsRequired().HasDefaultValue("BDT");
                entity.Property(tenant => tenant.DefaultTimeZone).HasMaxLength(100).IsRequired().HasDefaultValue("Asia/Dhaka");
                entity.Property(tenant => tenant.DefaultCulture).HasMaxLength(10).IsRequired().HasDefaultValue("en-US");
                entity.Property(tenant => tenant.CountryCode).HasMaxLength(2);
                entity.Property(tenant => tenant.ApplicationDomain).HasMaxLength(255);
                entity.Property(tenant => tenant.StatusReason).HasMaxLength(500);
                entity.Property(tenant => tenant.UpdatedBy).HasMaxLength(450);
                entity.Property(tenant => tenant.LicenseKey).HasMaxLength(256);
                entity.Property(tenant => tenant.SubscriptionNumber).HasMaxLength(100);
                entity.Property(tenant => tenant.SubscriptionName).HasMaxLength(200);
                entity.Property(tenant => tenant.LicensePlan).HasMaxLength(50);
                entity.Property(tenant => tenant.LicenseBillingCycle).HasMaxLength(50);
                entity.Property(tenant => tenant.LicenseStatus).HasMaxLength(50);
                entity.Property(tenant => tenant.LicenseProjectName).HasMaxLength(200);
                entity.Property(tenant => tenant.LicenseAmount).HasPrecision(18, 2);
                entity.Property(tenant => tenant.RowVersion).IsRowVersion();
                entity.HasIndex(tenant => tenant.ApplicationDomain).IsUnique().HasFilter("[ApplicationDomain] IS NOT NULL");

                entity.HasData(new Tenant
                {
                    Id = Guid.Parse(AppConstants.DefaultTenantId),
                    CompanyName = "Default Tenant",
                    CompanyCode = "default",
                    TenantStatus = TenantStatus.Active,
                    OnboardingStatus = TenantOnboardingStatus.Completed,
                    ActivatedAt = new DateTime(2026, 1, 1),
                    OnboardingCompletedAt = new DateTime(2026, 1, 1),
                    CreatedAt = new DateTime(2026, 1, 1)
                });
            });

            // Global query filters for multi-tenancy and soft delete
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    var method = typeof(ApplicationDbContext).GetMethod(nameof(ConfigureGlobalFilters),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var generic = method!.MakeGenericMethod(entityType.ClrType);
                    generic.Invoke(this, [builder]);
                }
            }

            // Decimal precision
            foreach (var property in builder.Model.GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }

            // Concurrency tokens
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    builder.Entity(entityType.ClrType)
                        .Property(nameof(BaseEntity.RowVersion))
                        .IsRowVersion();
                }
            }

            ConfigureRelationships(builder);
            ConfigureTenantRelationships(builder);
            ConfigureIndexes(builder);
        }

        private static void ConfigureTenantRelationships(ModelBuilder builder)
        {
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    builder.Entity(entityType.ClrType)
                        .HasOne(typeof(Tenant), nameof(BaseEntity.Tenant))
                        .WithMany()
                        .HasForeignKey(nameof(BaseEntity.TenantId))
                        .OnDelete(DeleteBehavior.Restrict);
                }
            }

            builder.Entity<TenantSetting>()
                .HasOne(setting => setting.Tenant)
                .WithMany(tenant => tenant.TenantSettings)
                .HasForeignKey(setting => setting.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TenantSubscription>()
                .HasOne(subscription => subscription.Tenant)
                .WithMany(tenant => tenant.TenantSubscriptions)
                .HasForeignKey(subscription => subscription.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ApplicationUser>()
                .HasOne(user => user.Tenant)
                .WithMany(tenant => tenant.Users)
                .HasForeignKey(user => user.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private void ConfigureGlobalFilters<T>(ModelBuilder builder) where T : BaseEntity
        {
            // The filter is a lambda over the context instance, so CurrentTenantId is read when a
            // query is translated rather than when the model is built.
            builder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId && !e.IsDeleted);
        }

        private static void ConfigureRelationships(ModelBuilder builder)
        {
            builder.Entity<ApplicationRole>(entity =>
            {
                entity.Property(r => r.Description).HasMaxLength(256);

                // Identity registers a global unique RoleNameIndex on NormalizedName, which stops
                // two tenants from having roles with the same name. Replace it with a tenant-scoped
                // unique index on (Name, TenantId) so a role name is unique per tenant only.
                var identityRoleNameIndexes = entity.Metadata.GetIndexes()
                    .Where(index => index.Properties.Any(property => property.Name == "NormalizedName"))
                    .ToList();
                foreach (var index in identityRoleNameIndexes)
                    entity.Metadata.RemoveIndex(index);

                entity.HasIndex(r => new { r.Name, r.TenantId })
                    .IsUnique()
                    .HasDatabaseName("RoleNameIndex")
                    .HasFilter("[Name] IS NOT NULL");


                //b.HasIndex("TenantId", "NormalizedName")
                //       .IsUnique()
                //       .HasFilter("[NormalizedName] IS NOT NULL");
                //        .HasFilter("[Name] IS NOT NULL");

            });

            builder.Entity<Permission>(entity =>
            {
                entity.Property(p => p.Code).HasMaxLength(128).IsRequired();
                entity.Property(p => p.Name).HasMaxLength(128).IsRequired();
                entity.Property(p => p.Description).HasMaxLength(512);
                entity.Property(p => p.Resource).HasMaxLength(64).IsRequired();
                entity.Property(p => p.Action).HasMaxLength(64).IsRequired();
                entity.HasIndex(p => p.Code).IsUnique();
            });

            // Configure ApplicationRole relationships
            builder.Entity<ApplicationRole>()
                .HasMany(r => r.RolePermissions)
                .WithOne(rp => rp.Role)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure RolePermission relationships
            builder.Entity<RolePermission>()
                .HasKey(rp => new { rp.RoleId, rp.PermissionId });

            builder.Entity<RolePermission>()
                .HasIndex(rp => new { rp.TenantId, rp.RoleId, rp.PermissionId });

            builder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Brand>(b =>
            {
                b.Property(x => x.BrandCode).HasMaxLength(50);
                b.Property(x => x.LogoUrl).HasMaxLength(2048);
                b.Property(x => x.Status).HasMaxLength(32).HasDefaultValue("Active");
                b.Property(x => x.OriginCompany).HasMaxLength(200);
                b.Property(x => x.OriginCountry).HasMaxLength(100);
            });

            // Category hierarchy
            builder.Entity<Category>()
                .HasOne(c => c.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(c => c.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Product-brand
            builder.Entity<Product>()
                .HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.SetNull);

            // Account hierarchy
            builder.Entity<ChartOfAccount>()
                .HasOne(a => a.ParentAccount)
                .WithMany(a => a.SubAccounts)
                .HasForeignKey(a => a.ParentAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AccountMapping>()
                .HasOne(m => m.ChartOfAccount)
                .WithMany()
                .HasForeignKey(m => m.ChartOfAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AccountMapping>().HasIndex(m =>
                new { m.TenantId, m.TransactionType, m.MappingKey }).IsUnique();

            builder.Entity<AccountingPeriod>().HasIndex(p =>
                new { p.TenantId, p.StartDate, p.EndDate });

            builder.Entity<Expense>()
                .HasOne(e => e.ExpenseAccount)
                .WithMany()
                .HasForeignKey(e => e.ExpenseAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Expense>()
                .HasOne(e => e.PaymentAccount)
                .WithMany()
                .HasForeignKey(e => e.PaymentAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sales order items
            builder.Entity<SalesOrderItem>()
                .HasOne(i => i.SalesOrder)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.SalesOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Purchase order items
            builder.Entity<PurchaseOrderItem>()
                .HasOne(i => i.PurchaseOrder)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Journal entry lines
            builder.Entity<JournalEntryLine>()
                .HasOne(l => l.JournalEntry)
                .WithMany(j => j.Lines)
                .HasForeignKey(l => l.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<JournalEntryLine>()
                .HasOne(l => l.ChartOfAccount)
                .WithMany(a => a.JournalEntryLines)
                .HasForeignKey(l => l.ChartOfAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // UoM conversions
            builder.Entity<UoMConversion>()
                .HasOne(c => c.FromUoM)
                .WithMany(u => u.FromConversions)
                .HasForeignKey(c => c.FromUoMId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<UoMConversion>()
                .HasOne(c => c.ToUoM)
                .WithMany(u => u.ToConversions)
                .HasForeignKey(c => c.ToUoMId)
                .OnDelete(DeleteBehavior.Restrict);

            // Exchange rates
            builder.Entity<ExchangeRate>()
                .HasOne(e => e.FromCurrency)
                .WithMany(c => c.FromExchangeRates)
                .HasForeignKey(e => e.FromCurrencyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExchangeRate>()
                .HasOne(e => e.ToCurrency)
                .WithMany(c => c.ToExchangeRates)
                .HasForeignKey(e => e.ToCurrencyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Invoice relationships - prevent cascading delete cycles
            builder.Entity<Invoice>()
                .HasOne(i => i.SalesOrder)
                .WithMany(o => o.Invoices)
                .HasForeignKey(i => i.SalesOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Invoice>()
                .HasOne(i => i.PurchaseOrder)
                .WithMany(o => o.Invoices)
                .HasForeignKey(i => i.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Invoice>()
                .HasOne(i => i.Customer)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Kit components
            builder.Entity<KitComponent>()
                .HasOne(kc => kc.Kit)
                .WithMany(k => k.Components)
                .HasForeignKey(kc => kc.KitId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<KitComponent>()
                .HasOne(kc => kc.ComponentProduct)
                .WithMany()
                .HasForeignKey(kc => kc.ComponentProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Stocktake items
            builder.Entity<StocktakeItem>()
                .HasOne(si => si.Stocktake)
                .WithMany(s => s.Items)
                .HasForeignKey(si => si.StocktakeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Stock movements have two links to Warehouse (source and target), so both
            // relationships must be configured explicitly. Warehouse.StockMovements is the
            // inverse of the source side; the target side has no collection navigation.
            builder.Entity<StockMovement>()
                .HasOne(m => m.FromWarehouse)
                .WithMany(w => w.StockMovements)
                .HasForeignKey(m => m.FromWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockMovement>()
                .HasOne(m => m.ToWarehouse)
                .WithMany()
                .HasForeignKey(m => m.ToWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockMovement>()
                .HasOne(m => m.ToBranch)
                .WithMany()
                .HasForeignKey(m => m.ToBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // Stock transfer batches
            builder.Entity<StockTransfer>()
                .HasOne(t => t.FromWarehouse)
                .WithMany()
                .HasForeignKey(t => t.FromWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockTransfer>()
                .HasOne(t => t.ToWarehouse)
                .WithMany()
                .HasForeignKey(t => t.ToWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockTransferItem>()
                .HasOne(i => i.StockTransfer)
                .WithMany(t => t.Items)
                .HasForeignKey(i => i.StockTransferId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StockTransferItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockTransferItem>()
                .HasOne(i => i.FromInventory)
                .WithMany()
                .HasForeignKey(i => i.FromInventoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockTransferItem>()
                .HasOne(i => i.ToInventory)
                .WithMany()
                .HasForeignKey(i => i.ToInventoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Purchase return items
            builder.Entity<PurchaseReturnItem>()
                .HasOne(ri => ri.PurchaseReturn)
                .WithMany(r => r.Items)
                .HasForeignKey(ri => ri.PurchaseReturnId)
                .OnDelete(DeleteBehavior.Cascade);

            // Sales quote items
            builder.Entity<SalesQuoteItem>()
                .HasOne(qi => qi.SalesQuote)
                .WithMany(q => q.Items)
                .HasForeignKey(qi => qi.SalesQuoteId)
                .OnDelete(DeleteBehavior.Cascade);

            // RFQ items
            builder.Entity<RfqItem>()
                .HasOne(ri => ri.RfqRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(ri => ri.RfqRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            // RFQ supplier responses
            builder.Entity<RfqSupplierResponse>()
                .HasOne(rs => rs.RfqRequest)
                .WithMany(r => r.SupplierResponses)
                .HasForeignKey(rs => rs.RfqRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<RfqSupplierResponse>()
                .HasOne(rs => rs.Supplier)
                .WithMany(s => s.RfqResponses)
                .HasForeignKey(rs => rs.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bank statement lines
            builder.Entity<BankStatementLine>()
                .HasOne(l => l.BankStatement)
                .WithMany(s => s.Lines)
                .HasForeignKey(l => l.BankStatementId)
                .OnDelete(DeleteBehavior.Cascade);

            // Webhook delivery logs
            builder.Entity<WebhookDeliveryLog>()
                .HasOne(l => l.Subscription)
                .WithMany(s => s.DeliveryLogs)
                .HasForeignKey(l => l.SubscriptionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Custom field values
            builder.Entity<CustomFieldValue>()
                .HasOne(v => v.Definition)
                .WithMany(d => d.Values)
                .HasForeignKey(v => v.DefinitionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Approval request steps
            builder.Entity<ApprovalRequestStep>()
                .HasOne(s => s.ApprovalRequest)
                .WithMany(r => r.Steps)
                .HasForeignKey(s => s.ApprovalRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            // Prevent multiple cascade paths for SalesOrder relationships
            builder.Entity<DeliveryNote>()
                .HasOne(dn => dn.SalesOrder)
                .WithMany(o => o.DeliveryNotes)
                .HasForeignKey(dn => dn.SalesOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Shipment>()
                .HasOne(s => s.SalesOrder)
                .WithMany(o => o.Shipments)
                .HasForeignKey(s => s.SalesOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Purchase returns
            builder.Entity<PurchaseReturn>()
                .HasOne(pr => pr.PurchaseOrder)
                .WithMany(po => po.Returns)
                .HasForeignKey(pr => pr.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // PriceList items
            builder.Entity<PriceListItem>()
                .HasOne(pi => pi.PriceList)
                .WithMany(pl => pl.Items)
                .HasForeignKey(pi => pi.PriceListId)
                .OnDelete(DeleteBehavior.Cascade);

            // Inventory - prevent cascading deletes
            builder.Entity<Inventory>()
                .HasOne(i => i.Product)
                .WithMany(p => p.Inventories)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Inventory>()
                .HasOne(i => i.Warehouse)
                .WithMany(w => w.Inventories)
                .HasForeignKey(i => i.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Tax jurisdictions
            builder.Entity<TaxRate>()
                .HasOne(t => t.TaxJurisdiction)
                .WithMany(j => j.TaxRates)
                .HasForeignKey(t => t.TaxJurisdictionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Landed cost allocations
            builder.Entity<LandedCostAllocation>()
                .HasOne(a => a.Component)
                .WithMany(c => c.Allocations)
                .HasForeignKey(a => a.ComponentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Product Serials
            builder.Entity<ProductSerial>()
                .HasOne(ps => ps.Product)
                .WithMany(p => p.Serials)
                .HasForeignKey(ps => ps.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductSerial>()
                .HasOne(ps => ps.Warehouse)
                .WithMany()
                .HasForeignKey(ps => ps.WarehouseId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<ProductSerial>()
                .HasOne(ps => ps.Supplier)
                .WithMany()
                .HasForeignKey(ps => ps.SupplierId)
                .OnDelete(DeleteBehavior.SetNull);
        }

        private static void ConfigureIndexes(ModelBuilder builder)
        {
            // The multi-tenant global filter puts `TenantId = @tenant AND IsDeleted = 0` on every query,
            // and the grids sort by a date column. An index that leads with the filter columns and
            // then the sort column lets SQL Server seek the page instead of scanning and sorting the
            // whole table, which is what the list pages do on every page change.
            builder.Entity<PurchaseOrder>().HasIndex(o => new { o.TenantId, o.IsDeleted, o.PurchaseDate });
            builder.Entity<SalesOrder>().HasIndex(o => new { o.TenantId, o.IsDeleted, o.OrderDate });
            builder.Entity<Stocktake>().HasIndex(s => new { s.TenantId, s.IsDeleted, s.StartDate });
            builder.Entity<Stocktake>().HasIndex(s => new { s.TenantId, s.IsDeleted, s.Status });
            builder.Entity<StockMovement>().HasIndex(m => new { m.TenantId, m.IsDeleted, m.MovementDate });
            builder.Entity<Inventory>().HasIndex(i => new { i.TenantId, i.IsDeleted, i.WarehouseId });
            builder.Entity<SalesQuote>().HasIndex(q => new { q.TenantId, q.IsDeleted, q.QuoteDate });
            builder.Entity<PurchaseReturn>().HasIndex(r => new { r.TenantId, r.IsDeleted, r.CreatedAt });
            builder.Entity<SalesReturn>().HasIndex(r => new { r.TenantId, r.IsDeleted, r.CreatedAt });
            builder.Entity<Kit>().HasIndex(k => new { k.TenantId, k.IsDeleted });

            builder.Entity<Product>().HasIndex(p => new { p.TenantId, p.SKU }).IsUnique();
            builder.Entity<Product>().HasIndex(p => p.Barcode);
            builder.Entity<Product>().HasIndex(p => new { p.TenantId, p.Name });

            builder.Entity<Category>().HasIndex(c => new { c.TenantId, c.Name });
            builder.Entity<Brand>().HasIndex(b => new { b.TenantId, b.Name });
            builder.Entity<Brand>().HasIndex(b => new { b.TenantId, b.BrandCode });

            builder.Entity<Inventory>().HasIndex(i => new { i.TenantId, i.ProductId, i.WarehouseId }).IsUnique();

            builder.Entity<Customer>().HasIndex(c => new { c.TenantId, c.CustomerEmail });
            builder.Entity<Customer>().HasIndex(c => new { c.TenantId, c.CustomerName });

            builder.Entity<Supplier>().HasIndex(s => new { s.TenantId, s.SupplierEmail });

            builder.Entity<SalesOrder>().HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
            builder.Entity<SalesOrder>().HasIndex(o => new { o.TenantId, o.Status });
            builder.Entity<SalesOrder>().HasIndex(o => new { o.TenantId, o.OrderDate });

            builder.Entity<PurchaseOrder>().HasIndex(o => new { o.TenantId, o.OrderNumber }).IsUnique();
            builder.Entity<PurchaseOrder>().HasIndex(o => new { o.TenantId, o.Status });

            builder.Entity<ChartOfAccount>().HasIndex(a => new { a.TenantId, a.Code }).IsUnique();

            builder.Entity<JournalEntry>().HasIndex(j => new { j.TenantId, j.JournalNo });
            builder.Entity<JournalEntry>().HasIndex(j => new { j.TenantId, j.EntryDate });
            builder.Entity<JournalEntry>().HasIndex(j => new { j.TenantId, j.SourceType, j.SourceId }).IsUnique();
            builder.Entity<JournalEntryLine>().HasIndex(l => new { l.TenantId, l.ChartOfAccountId });

            builder.Entity<Invoice>().HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
            builder.Entity<Invoice>().HasIndex(i => new { i.TenantId, i.DueDate });

            builder.Entity<SalesQuote>().HasIndex(q => new { q.TenantId, q.QuoteNumber }).IsUnique();

            builder.Entity<StockMovement>().HasIndex(m => new { m.TenantId, m.MovementDate });
            builder.Entity<StockMovement>().HasIndex(m => new { m.TenantId, m.ProductId });
            builder.Entity<StockTransfer>().HasIndex(t => new { t.TenantId, t.TransferNumber }).IsUnique();
            builder.Entity<StockTransfer>().HasIndex(t => new { t.TenantId, t.IsDeleted, t.TransferDate });

            builder.Entity<AuditLog>().HasIndex(a => new { a.TenantId, a.TableName, a.RecordId });
            builder.Entity<AuditLog>().HasIndex(a => new { a.TenantId, a.Timestamp });

            builder.Entity<Warehouse>().HasIndex(w => new { w.TenantId, w.Code }).IsUnique();

            builder.Entity<Currency>().HasIndex(c => new { c.TenantId, c.Code }).IsUnique();

            builder.Entity<ProductSerial>().HasIndex(ps => new { ps.TenantId, ps.SerialNumber }).IsUnique();
            builder.Entity<ProductSerial>().HasIndex(ps => new { ps.TenantId, ps.ProductId });
            builder.Entity<ProductSerial>().HasIndex(ps => new { ps.TenantId, ps.Status });

            builder.Entity<ApplicationUser>().HasIndex(u => new { u.TenantId, u.NormalizedUserName });
            builder.Entity<ApplicationUser>().HasIndex(u => new { u.TenantId, u.NormalizedEmail });
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (DisableAuditLogging)
                return await base.SaveChangesAsync(cancellationToken);

            var auditEntries = OnBeforeSaveChanges();
            var result = await base.SaveChangesAsync(cancellationToken);
            await OnAfterSaveChanges(auditEntries, cancellationToken);
            return result;
        }

        private List<AuditEntry> OnBeforeSaveChanges()
        {
            ChangeTracker.DetectChanges();
            var auditEntries = new List<AuditEntry>();

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                    continue;

                if (entry.Entity is BaseEntity baseEntity)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            baseEntity.TenantId = CurrentTenantId;
                            baseEntity.CreatedAt = DateTime.UtcNow;
                            baseEntity.CreatedBy = CurrentUserId ?? "system";
                            break;
                        case EntityState.Modified:
                            baseEntity.UpdatedAt = DateTime.UtcNow;
                            baseEntity.UpdatedBy = CurrentUserId ?? "system";
                            break;
                    }
                }

                var auditEntry = new AuditEntry(entry)
                {
                    TableName = entry.Entity.GetType().Name,
                    UserId = CurrentUserId,
                    TenantId = CurrentTenantId
                };
                auditEntries.Add(auditEntry);

                foreach (var property in entry.Properties)
                {
                    if (property.IsTemporary)
                    {
                        auditEntry.TemporaryProperties.Add(property);
                        continue;
                    }

                    string propertyName = property.Metadata.Name;

                    switch (entry.State)
                    {
                        case EntityState.Added:
                            auditEntry.Action = "Created";
                            auditEntry.NewValues[propertyName] = property.CurrentValue;
                            break;
                        case EntityState.Deleted:
                            auditEntry.Action = "Deleted";
                            auditEntry.OldValues[propertyName] = property.OriginalValue;
                            break;
                        case EntityState.Modified:
                            if (property.IsModified)
                            {
                                auditEntry.Action = "Updated";
                                auditEntry.OldValues[propertyName] = property.OriginalValue;
                                auditEntry.NewValues[propertyName] = property.CurrentValue;
                            }
                            break;
                    }
                }
            }

            return auditEntries;
        }

        private async Task OnAfterSaveChanges(List<AuditEntry> auditEntries, CancellationToken ct)
        {
            if (auditEntries.Count == 0) return;

            foreach (var entry in auditEntries)
            {
                foreach (var prop in entry.TemporaryProperties)
                {
                    if (prop.Metadata.IsPrimaryKey())
                        entry.RecordId = (Guid)prop.CurrentValue!;
                    else
                        entry.NewValues[prop.Metadata.Name] = prop.CurrentValue;
                }

                AuditLogs.Add(new AuditLog
                {
                    TenantId = entry.TenantId,
                    TableName = entry.TableName,
                    RecordId = entry.RecordId,
                    Action = entry.Action,
                    UserId = entry.UserId,
                    OldValues = entry.OldValues.Count == 0 ? null : JsonSerializer.Serialize(entry.OldValues),
                    NewValues = entry.NewValues.Count == 0 ? null : JsonSerializer.Serialize(entry.NewValues),
                    Timestamp = DateTime.UtcNow
                });
            }

            await base.SaveChangesAsync(ct);
        }
    }

    public class AuditEntry
    {
        public AuditEntry(EntityEntry entry) => Entry = entry;
        public EntityEntry Entry { get; }
        public string TableName { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public Guid TenantId { get; set; }
        public Guid RecordId { get; set; }
        public string Action { get; set; } = string.Empty;
        public Dictionary<string, object?> OldValues { get; } = new();
        public Dictionary<string, object?> NewValues { get; } = new();
        public List<PropertyEntry> TemporaryProperties { get; } = new();
    }
}