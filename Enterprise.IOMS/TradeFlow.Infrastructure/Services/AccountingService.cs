using AutoMapper;
using TradeFlow.Application.DTOs;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Domain.Exceptions;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Shared.Constants;
using TradeFlow.Shared.Helpers;
using Microsoft.EntityFrameworkCore;

namespace TradeFlow.Infrastructure.Services;

public class AccountingService : IAccountingService
{
    private readonly IMapper _mapper;
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public AccountingService(IMapper mapper, IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _mapper = mapper;
        _dbFactory = dbFactory;
    }

    public async Task<Guid> CreateJournalEntry(CreateJournalEntryDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(dto.EntryDate, _context);

        var totalDebits = dto.Lines.Sum(l => l.Debit);
        var totalCredits = dto.Lines.Sum(l => l.Credit);

        if (Math.Abs(totalDebits - totalCredits) > 0.01m)
            throw new JournalEntryImbalanceException(totalDebits, totalCredits);
        if (dto.Lines.Count < 2)
            throw new DomainException("A journal entry must contain at least two lines.");
        if (dto.Lines.Any(l => l.ChartOfAccountId == Guid.Empty))
            throw new DomainException("Every journal line must select an account.");
        if (dto.Lines.Any(l => l.Debit < 0 || l.Credit < 0))
            throw new DomainException("Debit and credit amounts cannot be negative.");
        if (dto.Lines.Any(l => (l.Debit > 0 && l.Credit > 0) || (l.Debit == 0 && l.Credit == 0)))
            throw new DomainException("Each journal line must have either a debit or a credit.");
        var accountIds = dto.Lines.Select(l => l.ChartOfAccountId).Distinct().ToList();
        var accounts = await _context.ChartOfAccounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync();
        if (accounts.Count != accountIds.Count || accounts.Any(a => !a.IsPostable || !a.IsActive))
            throw new DomainException("Every journal line must use an active postable account.");

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = dto.EntryDate,
            Description = dto.Description,
            SourceType = dto.SourceType,
            SourceId = dto.SourceId,
            Status = JournalStatus.Posted,
            IsAutoPosted = false
        };

        foreach (var line in dto.Lines)
        {
            entry.Lines.Add(new JournalEntryLine
            {
                ChartOfAccountId = line.ChartOfAccountId,
                Debit = line.Debit,
                Credit = line.Credit,
                Description = line.Description,
                CustomerId = line.CustomerId,
                SupplierId = line.SupplierId
            });
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
        return entry.Id;
    }

    public async Task AutoPostSalesEntry(string salesOrderId, decimal amount, decimal costAmount, decimal taxAmount = 0,
        decimal discountAmount = 0, decimal freightRevenue = 0)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(DateTime.UtcNow, _context);
        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == TransactionType.SalesInvoice && j.SourceId == salesOrderId
            && !j.IsReversed && j.ReversalOfId == null))
            throw new DomainException($"Sales order {salesOrderId} is already auto-posted.");

        var arAccount = await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
            AccountCodes.AccountsReceivable, AccountMappingKeys.AccountsReceivable, AccountMappingKeys.LegacyAr);
        var revenueAccount = await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
            AccountCodes.SalesRevenue, AccountMappingKeys.SalesRevenue, AccountMappingKeys.LegacyRevenue);
        var cogsAccount = await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
            AccountCodes.CostOfGoodsSold, AccountMappingKeys.Cogs);
        var inventoryAccount = await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
            AccountCodes.Inventory, AccountMappingKeys.Inventory);
        var outputTaxAccount = await ResolveOptionalMappedAccount(_context, TransactionType.SalesInvoice,
            AccountCodes.OutputTax, AccountMappingKeys.SalesTaxPayable, AccountMappingKeys.OutputVat);
        if (discountAmount < 0 || freightRevenue < 0)
            throw new DomainException("Discount and freight revenue cannot be negative.");

        var netSales = amount - taxAmount;
        if (netSales < 0)
            throw new DomainException("Tax amount cannot exceed sales amount.");

        var goodsRevenue = netSales + discountAmount - freightRevenue;
        if (goodsRevenue < 0)
            throw new DomainException("Freight revenue cannot exceed net sales plus discount.");

        var discountAccount = discountAmount > 0
            ? await ResolveMappedAccount(_context, TransactionType.SalesInvoice, AccountCodes.SalesReturns,
                AccountMappingKeys.SalesDiscount, AccountMappingKeys.SalesReturn, AccountMappingKeys.LegacySalesReturns)
            : null;
        var freightAccount = freightRevenue > 0
            ? await ResolveMappedAccount(_context, TransactionType.SalesInvoice, AccountCodes.SalesRevenue,
                AccountMappingKeys.SalesFreightRevenue, AccountMappingKeys.SalesRevenue, AccountMappingKeys.LegacyRevenue)
            : null;

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: Sales Order approved",
            SourceType = TransactionType.SalesInvoice,
            SourceId = salesOrderId,
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };

        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = arAccount.Id, Debit = amount, Credit = 0, Description = "Accounts Receivable" });
        if (goodsRevenue > 0)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = revenueAccount.Id, Debit = 0, Credit = goodsRevenue, Description = "Sales Revenue" });
        if (freightAccount != null)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = freightAccount.Id, Debit = 0, Credit = freightRevenue, Description = "Freight Revenue" });
        if (discountAccount != null)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = discountAccount.Id, Debit = discountAmount, Credit = 0, Description = "Sales Discount" });
        if (taxAmount > 0)
        {
            if (outputTaxAccount == null)
                throw new DomainException($"Output tax account is not configured. Map {AccountMappingKeys.SalesTaxPayable} or {AccountMappingKeys.OutputVat}.");
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = outputTaxAccount.Id, Debit = 0, Credit = taxAmount, Description = "Output Tax" });
        }
        if (costAmount > 0)
        {
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = cogsAccount.Id, Debit = costAmount, Credit = 0, Description = "Cost of Goods Sold" });
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inventoryAccount.Id, Debit = 0, Credit = costAmount, Description = "Inventory issued" });
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task AutoPostPurchaseEntry(string purchaseOrderId, decimal amount, decimal taxAmount = 0,
        decimal discountAmount = 0, decimal freightExpense = 0)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(DateTime.UtcNow, _context);
        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == TransactionType.PurchaseInvoice && j.SourceId == purchaseOrderId
            && !j.IsReversed && j.ReversalOfId == null))
            throw new DomainException($"Purchase order {purchaseOrderId} is already auto-posted.");

        var inventoryAccount = await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice,
            AccountCodes.Inventory, AccountMappingKeys.Inventory);
        var apAccount = await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice,
            AccountCodes.AccountsPayable, AccountMappingKeys.AccountsPayable, AccountMappingKeys.LegacyAp);
        var inputTaxAccount = await ResolveOptionalMappedAccount(_context, TransactionType.PurchaseInvoice,
            AccountCodes.InputTax, AccountMappingKeys.PurchaseTax, AccountMappingKeys.InputVat);
        if (discountAmount < 0 || freightExpense < 0)
            throw new DomainException("Discount and freight expense cannot be negative.");
        if (discountAmount > amount + freightExpense)
            throw new DomainException("Purchase discount cannot exceed the purchase and freight amount.");

        var inventoryAmount = amount - taxAmount;
        if (inventoryAmount < 0)
            throw new DomainException("Tax amount cannot exceed purchase amount.");

        var discountAccount = discountAmount > 0
            ? await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice, AccountCodes.PurchaseDiscountReceived,
                AccountMappingKeys.PurchaseDiscount, AccountMappingKeys.SupplierPaymentDiscount, AccountMappingKeys.LegacyExpense)
            : null;
        var freightAccount = freightExpense > 0
            ? await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice, AccountCodes.FreightInward,
                AccountMappingKeys.PurchaseFreight, AccountMappingKeys.Inventory)
            : null;

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: Purchase order saved",
            SourceType = TransactionType.PurchaseInvoice,
            SourceId = purchaseOrderId,
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };

        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inventoryAccount.Id, Debit = inventoryAmount, Credit = 0, Description = "Inventory" });
        if (taxAmount > 0)
        {
            if (inputTaxAccount == null)
                throw new DomainException($"Input tax account is not configured. Map {AccountMappingKeys.PurchaseTax} or {AccountMappingKeys.InputVat}.");
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inputTaxAccount.Id, Debit = taxAmount, Credit = 0, Description = "Input Tax" });
        }
        if (freightAccount != null)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = freightAccount.Id, Debit = freightExpense, Credit = 0, Description = "Freight Inward" });
        if (discountAccount != null)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = discountAccount.Id, Debit = 0, Credit = discountAmount, Description = "Purchase Discount" });
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = apAccount.Id, Debit = 0, Credit = amount + freightExpense - discountAmount, Description = "Accounts Payable" });

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task AutoPostPurchasePayment(string purchaseOrderNumber, decimal amount,
        PaymentMethod paymentMethod = PaymentMethod.Cash)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(DateTime.UtcNow, _context);
        if (amount <= 0) throw new DomainException("Purchase payment amount must be positive.");

        var sourceId = $"{purchaseOrderNumber}-INITIAL-PAYMENT";
        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == TransactionType.SupplierPayment && j.SourceId == sourceId
            && !j.IsReversed && j.ReversalOfId == null))
            throw new DomainException($"Initial payment for purchase order {purchaseOrderNumber} is already posted.");

        var apAccount = await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
            AccountCodes.AccountsPayable, AccountMappingKeys.SupplierPaymentAp,
            AccountMappingKeys.AccountsPayable, AccountMappingKeys.LegacyAp);
        var paymentAccount = await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
            PaymentAccountFallbackCode(PaymentType.Payment, paymentMethod),
            PaymentAccountMappingKeys(PaymentType.Payment, paymentMethod));

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: Initial payment for purchase order {purchaseOrderNumber}",
            SourceType = TransactionType.SupplierPayment,
            SourceId = sourceId,
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };
        entry.Lines.Add(new JournalEntryLine
        {
            ChartOfAccountId = apAccount.Id,
            Debit = amount,
            Credit = 0,
            Description = "Accounts payable settlement"
        });
        entry.Lines.Add(new JournalEntryLine
        {
            ChartOfAccountId = paymentAccount.Id,
            Debit = 0,
            Credit = amount,
            Description = "Payment made"
        });

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task ReverseJournalEntry(Guid journalEntryId, string reason)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var original = await _context.JournalEntries
            .Include(j => j.Lines).ThenInclude(l => l.ChartOfAccount)
            .FirstOrDefaultAsync(j => j.Id == journalEntryId)
            ?? throw new EntityNotFoundException("JournalEntry", journalEntryId);

        if (original.IsReversed)
            throw new DomainException("This journal entry has already been reversed.");
        await EnsurePeriodOpen(DateTime.UtcNow, _context);

        var reversal = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = DateTime.UtcNow,
            Description = $"Reversal of {original.JournalNo}: {reason}",
            SourceType = original.SourceType,
            SourceId = original.SourceId,
            Status = JournalStatus.Posted,
            IsAutoPosted = true,
            ReversalOfId = original.Id
        };

        foreach (var line in original.Lines)
        {
            reversal.Lines.Add(new JournalEntryLine
            {
                ChartOfAccountId = line.ChartOfAccountId,
                Debit = line.Credit,
                Credit = line.Debit,
                Description = $"Reversal: {line.Description}"
            });
        }

        original.IsReversed = true;
        _context.JournalEntries.Add(reversal);
        await _context.SaveChangesAsync();
    }

    public async Task<TrialBalanceDto> GetTrialBalance(DateTime asOfDate)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var accounts = await _context.ChartOfAccounts.ToListAsync();
        var lines = new List<TrialBalanceLineDto>();

        foreach (var account in accounts)
        {
            var journalLines = await _context.JournalEntryLines
                .Include(l => l.JournalEntry)
                .Where(l => l.ChartOfAccountId == account.Id
                    && l.JournalEntry.Status == JournalStatus.Posted
                    && l.JournalEntry.EntryDate <= asOfDate)
                .ToListAsync();

            var debit = journalLines.Sum(l => l.Debit);
            var credit = journalLines.Sum(l => l.Credit);

            if (debit != 0 || credit != 0)
            {
                lines.Add(new TrialBalanceLineDto(account.Code, account.Name, account.AccountType, debit, credit));
            }
        }

        return new TrialBalanceDto(asOfDate, lines, lines.Sum(l => l.Debit), lines.Sum(l => l.Credit));
    }

    public async Task<ProfitAndLossDto> GetProfitAndLoss(DateTime from, DateTime to)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var journalLines = await _context.JournalEntryLines
            .Include(l => l.ChartOfAccount)
            .Include(l => l.JournalEntry)
            .Where(l => l.JournalEntry.Status == JournalStatus.Posted
                && l.JournalEntry.EntryDate >= from && l.JournalEntry.EntryDate <= to)
            .ToListAsync();

        var revenueLines = journalLines
            .Where(l => l.ChartOfAccount.AccountType == AccountType.Revenue)
            .GroupBy(l => new { l.ChartOfAccount.Code, l.ChartOfAccount.Name })
            .Select(g => new PnlLineDto(g.Key.Code, g.Key.Name, g.Sum(l => l.Credit - l.Debit)))
            .ToList();

        var expenseLines = journalLines
            .Where(l => l.ChartOfAccount.AccountType == AccountType.Expense)
            .GroupBy(l => new { l.ChartOfAccount.Code, l.ChartOfAccount.Name })
            .Select(g => new PnlLineDto(g.Key.Code, g.Key.Name, g.Sum(l => l.Debit - l.Credit)))
            .ToList();

        var totalRevenue = revenueLines.Sum(l => l.Amount);
        var totalExpenses = expenseLines.Sum(l => l.Amount);

        return new ProfitAndLossDto(from, to, totalRevenue, totalExpenses, totalRevenue - totalExpenses,
            revenueLines, expenseLines);
    }

    public async Task<BalanceSheetDto> GetBalanceSheet(DateTime asOfDate)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var journalLines = await _context.JournalEntryLines
            .Include(l => l.ChartOfAccount)
            .Include(l => l.JournalEntry)
            .Where(l => l.JournalEntry.Status == JournalStatus.Posted
                && l.JournalEntry.EntryDate <= asOfDate)
            .ToListAsync();

        BsLineDto MapLine(IGrouping<(string Code, string Name), JournalEntryLine> g, AccountType type)
        {
            var balance = type is AccountType.Asset or AccountType.Expense
                ? g.Sum(l => l.Debit - l.Credit)
                : g.Sum(l => l.Credit - l.Debit);
            return new BsLineDto(g.Key.Code, g.Key.Name, balance);
        }

        var grouped = journalLines.GroupBy(l => (l.ChartOfAccount.Code, l.ChartOfAccount.Name, l.ChartOfAccount.AccountType));

        var assets = grouped.Where(g => g.Key.AccountType == AccountType.Asset)
            .Select(g => new BsLineDto(g.Key.Code, g.Key.Name, g.Sum(l => l.Debit - l.Credit))).ToList();
        var liabilities = grouped.Where(g => g.Key.AccountType == AccountType.Liability)
            .Select(g => new BsLineDto(g.Key.Code, g.Key.Name, g.Sum(l => l.Credit - l.Debit))).ToList();
        var equity = grouped.Where(g => g.Key.AccountType == AccountType.Equity)
            .Select(g => new BsLineDto(g.Key.Code, g.Key.Name, g.Sum(l => l.Credit - l.Debit))).ToList();

        // Add retained earnings (revenue - expense) to equity
        var revenue = journalLines.Where(l => l.ChartOfAccount.AccountType == AccountType.Revenue).Sum(l => l.Credit - l.Debit);
        var expenses = journalLines.Where(l => l.ChartOfAccount.AccountType == AccountType.Expense).Sum(l => l.Debit - l.Credit);
        equity.Add(new BsLineDto("RE", "Retained Earnings", revenue - expenses));

        return new BalanceSheetDto(asOfDate, assets.Sum(a => a.Amount), liabilities.Sum(l => l.Amount),
            equity.Sum(e => e.Amount), assets, liabilities, equity);
    }

    public async Task<PagedResult<JournalEntryDto>> GetJournalEntries(string? search, int page, int pageSize)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var query = _context.JournalEntries
            .Include(j => j.Lines).ThenInclude(l => l.ChartOfAccount)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(j => j.JournalNo.Contains(search) || (j.Description != null && j.Description.Contains(search)));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(j => j.EntryDate)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<JournalEntryDto>(_mapper.Map<List<JournalEntryDto>>(items), total, page, pageSize);
    }

    public async Task<PagedResult<AccountModelDto>> GetAccounts(string? search, AccountType? type, int page, int pageSize)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var query = _context.ChartOfAccounts.Include(a => a.ParentAccount).AsQueryable();

        if (type.HasValue) query = query.Where(a => a.AccountType == type.Value || a.AccountType == AccountType.Group);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Code.Contains(search) || a.Name.Contains(search));

        var total = await query.CountAsync();
        var items = await query.OrderBy(a => a.Code)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var dtos = new List<AccountModelDto>();
        foreach (var account in items)
        {
            var balance = await GetAccountBalance(account.Id, _context);
            var dto = _mapper.Map<AccountModelDto>(account);
            dto.Balance = balance.Balance;
            dto.Debit = balance.Debit;
            dto.Credit = balance.Credit;
            dtos.Add(dto);
        }

        return new PagedResult<AccountModelDto>(dtos, total, page, pageSize);
    }

    public async Task<List<AccountModelDto>> GetChartOfAccounts()
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var accounts = await _context.ChartOfAccounts
            .Include(a => a.ParentAccount)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        var dtos = new List<AccountModelDto>();
        foreach (var account in accounts)
        {
            var balance = await GetAccountBalance(account.Id, _context);            
            var dto = _mapper.Map<AccountModelDto>(account);
            dto.Balance = balance.Balance;
            dto.Debit = balance.Debit;
            dto.Credit = balance.Credit;
            dtos.Add(dto);
        }
        return dtos;
    }

    public async Task<Guid> CreateAccount(AccountModelDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var exists = await _context.ChartOfAccounts.AnyAsync(a => a.Code == dto.Code);
        if (exists) throw new DomainException($"Account with code {dto.Code} already exists.");
        if (dto.ParentAccountId.HasValue)
        {
            var parent = await _context.ChartOfAccounts.FindAsync(dto.ParentAccountId.Value)
                ?? throw new DomainException("Parent account was not found.");
           // if (parent.AccountType != dto.AccountType)
               // throw new DomainException("Parent and child accounts must have the same account type.");
        }
        if (dto.IsPostable == false && dto.ParentAccountId.HasValue)
            throw new DomainException("A group account cannot be a postable child account.");

        var account = new ChartOfAccount
        {
            Code = dto.Code,
            Name = dto.Name,
            AccountType = dto.AccountType,
            ParentAccountId = dto.ParentAccountId,
            IsPostable = dto.IsPostable ?? true,
            NormalBalance = dto.NormalBalance,
            //IsContraAccount = dto.IsContraAccount ?? false,
            CurrencyId = dto.CurrencyId,
            Description = dto.Description
        };

        _context.ChartOfAccounts.Add(account);
        await _context.SaveChangesAsync();
        return account.Id;
    }

    public async Task UpdateAccount(AccountModelDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        if (!dto.Id.HasValue)
            throw new DomainException("Account id is required.");

        var account = await _context.ChartOfAccounts.FindAsync(dto.Id.Value)
            ?? throw new EntityNotFoundException("ChartOfAccount", dto.Id.Value);

        if (await _context.ChartOfAccounts.AnyAsync(a => a.Id != dto.Id.Value && a.Code == dto.Code))
            throw new DomainException($"Account with code {dto.Code} already exists.");
        if (dto.ParentAccountId == dto.Id)
            throw new DomainException("An account cannot be its own parent.");
        if (dto.ParentAccountId.HasValue)
        {
            var parent = await _context.ChartOfAccounts.FindAsync(dto.ParentAccountId.Value)
                ?? throw new DomainException("Parent account was not found.");
            //if (parent.AccountType != dto.AccountType)
             //   throw new DomainException("Parent and child accounts must have the same account type.");
            if (await AccountHierarchyCreatesCycle(dto.Id.Value, dto.ParentAccountId.Value, _context))
                throw new DomainException("The selected parent would create a circular hierarchy.");
        }

        if (dto.Code != account.Code && account.IsSystemAccount)
            throw new DomainException("System account codes cannot be changed.");
        if (account.IsSystemAccount && dto.IsActive == false)
            throw new DomainException("System accounts cannot be deactivated.");
        if (dto.IsPostable == false)
        {
            var hasLines = await _context.JournalEntryLines.AnyAsync(l => l.ChartOfAccountId == account.Id);
            if (hasLines)
                throw new DomainException("An account with journal activity cannot become non-postable.");
        }

        account.Code = dto.Code;
        account.Name = dto.Name;
        account.AccountType = dto.AccountType;
        account.ParentAccountId = dto.ParentAccountId;
        account.IsPostable = dto.IsPostable ?? account.IsPostable;
        account.NormalBalance = dto.NormalBalance;
        //account.IsContraAccount = dto.IsContraAccount ?? false;
        account.CurrencyId = dto.CurrencyId;
        account.IsActive = dto.IsActive ?? true;
        account.Description = dto.Description;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAccount(Guid id)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var account = await _context.ChartOfAccounts.FindAsync(id)
            ?? throw new EntityNotFoundException("ChartOfAccount", id);

        if (account.IsSystemAccount)
            throw new DomainException("System accounts cannot be deleted.");
        if (await _context.ChartOfAccounts.AnyAsync(a => a.ParentAccountId == id))
            throw new DomainException("This account has sub-accounts and cannot be deleted.");
        if (await _context.JournalEntryLines.AnyAsync(l => l.ChartOfAccountId == id))
            throw new DomainException("This account has journal entries and cannot be deleted.");
        if (await _context.AccountMappings.AnyAsync(m => m.ChartOfAccountId == id))
            throw new DomainException("This account is used in account mappings and cannot be deleted.");
        if (await _context.Expenses.AnyAsync(e => e.ExpenseAccountId == id || e.PaymentAccountId == id))
            throw new DomainException("This account is used by expenses and cannot be deleted.");

        _context.ChartOfAccounts.Remove(account);
        await _context.SaveChangesAsync();
    }

    public async Task AutoPostSalesReturn(string returnNumber, decimal amount, decimal costAmount)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(DateTime.UtcNow, _context);
        if (await _context.JournalEntries.AnyAsync(j => j.SourceType == TransactionType.SalesReturn && j.SourceId == returnNumber))
            throw new DomainException($"Sales return {returnNumber} is already posted.");

        var salesReturns = await ResolveMappedAccount(_context, TransactionType.SalesReturn,
            AccountCodes.SalesReturns, AccountMappingKeys.SalesReturn, AccountMappingKeys.LegacySalesReturns);
        var ar = await FindMappedAccount(_context, TransactionType.SalesReturn, AccountMappingKeys.SalesReturnReceivable)
            ?? await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
                AccountCodes.AccountsReceivable, AccountMappingKeys.AccountsReceivable, AccountMappingKeys.LegacyAr);
        var inventory = await FindMappedAccount(_context, TransactionType.SalesReturn, AccountMappingKeys.SalesReturnInventory)
            ?? await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
                AccountCodes.Inventory, AccountMappingKeys.Inventory);
        var cogs = await FindMappedAccount(_context, TransactionType.SalesReturn, AccountMappingKeys.SalesReturnCogs)
            ?? await ResolveMappedAccount(_context, TransactionType.SalesInvoice,
                AccountCodes.CostOfGoodsSold, AccountMappingKeys.Cogs);
        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(), EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: Sales return {returnNumber}",
            SourceType = TransactionType.SalesReturn, SourceId = returnNumber,
            Status = JournalStatus.Posted, IsAutoPosted = true
        };
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = salesReturns.Id, Debit = amount, Credit = 0, Description = "Sales return" });
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = ar.Id, Debit = 0, Credit = amount, Description = "Accounts receivable reversal" });
        if (costAmount > 0)
        {
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inventory.Id, Debit = costAmount, Credit = 0, Description = "Inventory returned" });
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = cogs.Id, Debit = 0, Credit = costAmount, Description = "COGS reversal" });
        }
        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task AutoPostPurchaseReturn(string returnNumber, decimal amount, decimal taxAmount = 0)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(DateTime.UtcNow, _context);
        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == TransactionType.PurchaseReturn && j.SourceId == returnNumber
            && !j.IsReversed && j.ReversalOfId == null))
            throw new DomainException($"Purchase return {returnNumber} is already posted.");
        if (amount <= 0) throw new DomainException("Purchase return amount must be positive.");
        if (taxAmount < 0) throw new DomainException("Purchase return tax cannot be negative.");

        var ap = await FindMappedAccount(_context, TransactionType.PurchaseReturn, AccountMappingKeys.PurchaseReturnAp)
            ?? await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice,
                AccountCodes.AccountsPayable, AccountMappingKeys.AccountsPayable, AccountMappingKeys.LegacyAp);
        var inventory = await FindMappedAccount(_context, TransactionType.PurchaseReturn, AccountMappingKeys.PurchaseReturnInventory)
            ?? await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice,
                AccountCodes.Inventory, AccountMappingKeys.Inventory);
        var inputTax = taxAmount > 0
            ? await FindMappedAccount(_context, TransactionType.PurchaseReturn, AccountMappingKeys.PurchaseReturnTax)
                ?? await ResolveMappedAccount(_context, TransactionType.PurchaseInvoice,
                    AccountCodes.InputTax, AccountMappingKeys.PurchaseTax, AccountMappingKeys.InputVat)
            : null;

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(), EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: Purchase return {returnNumber}",
            SourceType = TransactionType.PurchaseReturn, SourceId = returnNumber,
            Status = JournalStatus.Posted, IsAutoPosted = true
        };
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = ap.Id, Debit = amount + taxAmount, Credit = 0, Description = "Accounts payable reversal" });
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inventory.Id, Debit = 0, Credit = amount, Description = "Inventory returned" });
        if (taxAmount > 0 && inputTax != null)
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inputTax.Id, Debit = 0, Credit = taxAmount, Description = "Input tax reversal" });
        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task AutoPostCreditNote(string creditNoteNumber, decimal amount)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await PostSimpleAdjustmentAsync(_context, creditNoteNumber, TransactionType.CreditNote,
            AccountCodes.SalesReturns, AccountMappingKeys.SalesReturn,
            AccountCodes.AccountsReceivable, AccountMappingKeys.AccountsReceivable, amount, "Credit note");
    }

    public async Task AutoPostDebitNote(string debitNoteNumber, decimal amount)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await PostSimpleAdjustmentAsync(_context, debitNoteNumber, TransactionType.DebitNote,
            AccountCodes.OperatingExpenses, AccountMappingKeys.ExpenseDefault,
            AccountCodes.AccountsPayable, AccountMappingKeys.AccountsPayable, amount, "Debit note");
    }

    public async Task<Guid> RecordExpense(string expenseNumber, DateTime expenseDate, decimal amount, decimal taxAmount,
        Guid expenseAccountId, Guid paymentAccountId, Guid? supplierId, string? description)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(expenseDate, _context);
        if (amount <= 0) throw new DomainException("Expense amount must be positive.");

        var expense = new Expense
        {
            ExpenseNumber = expenseNumber, ExpenseDate = expenseDate, Amount = amount,
            TaxAmount = taxAmount, ExpenseAccountId = expenseAccountId,
            PaymentAccountId = paymentAccountId, SupplierId = supplierId,
            Description = description
        };
        _context.Expenses.Add(expense);

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(), EntryDate = expenseDate,
            Description = description ?? $"Expense {expenseNumber}",
            SourceType = TransactionType.Expense, SourceId = expenseNumber,
            Status = JournalStatus.Posted, IsAutoPosted = true
        };
        var netAmount = amount - taxAmount;
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = expenseAccountId, Debit = netAmount, Credit = 0, Description = "Expense" });
        if (taxAmount > 0)
        {
            var inputTax = await ResolveMappedAccount(_context, TransactionType.Expense,
                AccountCodes.InputTax, AccountMappingKeys.ExpenseTax, AccountMappingKeys.InputVat);
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = inputTax.Id, Debit = taxAmount, Credit = 0, Description = "Input Tax" });
        }
        entry.Lines.Add(new JournalEntryLine
        {
            ChartOfAccountId = paymentAccountId,
            Debit = 0,
            Credit = amount,
            Description = supplierId.HasValue ? "Accounts payable" : "Payment"
        });
        _context.JournalEntries.Add(entry);
        expense.IsPosted = true;
        await _context.SaveChangesAsync();
        return expense.Id;
    }

    public async Task CloseAccountingPeriod(DateTime startDate, DateTime endDate)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) throw new DomainException("Period end cannot be before period start.");

        var overlapping = await _context.AccountingPeriods
            .Where(p => p.StartDate <= end && p.EndDate >= start)
            .ToListAsync();
        var open = overlapping.FirstOrDefault(p => !p.IsClosed);
        if (open != null)
        {
            open.IsClosed = true;
            open.ClosedAt = DateTime.UtcNow;
        }
        else
        {
            _context.AccountingPeriods.Add(new AccountingPeriod
            {
                StartDate = start, EndDate = end, IsClosed = true,
                ClosedAt = DateTime.UtcNow
            });
        }
        await _context.SaveChangesAsync();
    }

    public async Task<List<AccountMappingDto>> GetAccountMappings()
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        return await _context.AccountMappings
            .Include(m => m.ChartOfAccount)
            .OrderBy(m => m.TransactionType)
            .ThenBy(m => m.MappingKey)
            .Select(m => new AccountMappingDto(
                m.Id, m.TransactionType, m.MappingKey, m.ChartOfAccountId,
                m.ChartOfAccount.Code, m.ChartOfAccount.Name, m.IsActive))
            .ToListAsync();
    }

    public async Task<Guid> SaveAccountMapping(SaveAccountMappingDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var account = await _context.ChartOfAccounts.FindAsync(dto.ChartOfAccountId)
            ?? throw new EntityNotFoundException("ChartOfAccount", dto.ChartOfAccountId);
        if (!account.IsActive || !account.IsPostable)
            throw new DomainException("Mapped accounts must be active and postable.");

        var mappingKey = dto.MappingKey.Trim();
        var duplicateQuery = _context.AccountMappings.IgnoreQueryFilters().Where(m =>
            m.TransactionType == dto.TransactionType &&
            m.MappingKey.Trim().ToUpper() == mappingKey.ToUpper());
        if (dto.Id is { } existingId)
            duplicateQuery = duplicateQuery.Where(m => m.Id != existingId);
        if (await duplicateQuery.AnyAsync())
            throw new DomainException("This transaction mapping already exists.");

        AccountMapping mapping;
        if (dto.Id.HasValue)
        {
            mapping = await _context.AccountMappings.FindAsync(dto.Id.Value)
                ?? throw new EntityNotFoundException("AccountMapping", dto.Id.Value);
        }
        else
        {
            mapping = new AccountMapping();
            _context.AccountMappings.Add(mapping);
        }

        mapping.TransactionType = dto.TransactionType;
        mapping.MappingKey = mappingKey;
        mapping.ChartOfAccountId = dto.ChartOfAccountId;
        mapping.IsActive = dto.IsActive;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true)
        {
            throw new DomainException("This transaction mapping already exists.");
        }
        return mapping.Id;
    }

    public async Task DeleteAccountMapping(Guid id)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var mapping = await _context.AccountMappings.FindAsync(id)
            ?? throw new EntityNotFoundException("AccountMapping", id);
        _context.AccountMappings.Remove(mapping);
        await _context.SaveChangesAsync();
    }

    public async Task<Guid> PostOpeningBalance(DateTime openingDate, Guid accountId, decimal amount,
        string? description)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        if (amount == 0) throw new DomainException("Opening balance amount cannot be zero.");
        await EnsurePeriodOpen(openingDate, _context);

        var account = await _context.ChartOfAccounts.FindAsync(accountId)
            ?? throw new EntityNotFoundException("ChartOfAccount", accountId);
        if (!account.IsActive || !account.IsPostable)
            throw new DomainException("Opening balances require an active postable account.");

        var retained = await ResolveMappedAccount(_context, TransactionType.JournalEntry,
            AccountCodes.RetainedEarnings, AccountMappingKeys.RetainedEarnings);
        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = openingDate,
            Description = description ?? $"Opening balance - {account.Name}",
            SourceType = TransactionType.JournalEntry,
            SourceId = $"OPEN-{account.Code}-{openingDate:yyyyMMdd}",
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };

        if (amount > 0)
        {
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = account.Id, Debit = amount, Credit = 0, Description = "Opening balance" });
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = retained.Id, Debit = 0, Credit = amount, Description = "Opening retained earnings" });
        }
        else
        {
            var absoluteAmount = Math.Abs(amount);
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = retained.Id, Debit = absoluteAmount, Credit = 0, Description = "Opening retained earnings" });
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = account.Id, Debit = 0, Credit = absoluteAmount, Description = "Opening balance" });
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
        return entry.Id;
    }

    public async Task RecordPayment(CreatePaymentDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(dto.PaymentDate, _context);

        var invoice = await _context.Invoices.FindAsync(dto.InvoiceId)
            ?? throw new EntityNotFoundException("Invoice", dto.InvoiceId);

        if (dto.Amount <= 0) throw new DomainException("Payment amount must be positive.");
        if (dto.Amount > invoice.BalanceDue) throw new DomainException("Payment amount exceeds balance due.");

        var payment = new Payment
        {
            PaymentNumber = NumberGenerator.GenerateOrderNumber("PAY"),
            PaymentType = invoice.InvoiceType == InvoiceType.Sales ? PaymentType.Receipt : PaymentType.Payment,
            InvoiceId = dto.InvoiceId,
            CustomerId = invoice.CustomerId,
            SupplierId = invoice.SupplierId,
            Amount = dto.Amount,
            PaymentDate = dto.PaymentDate,
            PaymentMethod = dto.Method,
            Reference = dto.Reference,
            Notes = dto.Notes
        };

        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == (invoice.InvoiceType == InvoiceType.Sales
                ? TransactionType.CustomerPayment
                : TransactionType.SupplierPayment)
            && j.SourceId == payment.PaymentNumber))
            throw new DomainException($"Payment {payment.PaymentNumber} is already posted.");

        invoice.PaidAmount += dto.Amount;
        if (invoice.BalanceDue <= 0)
            invoice.Status = InvoiceStatus.Paid;
        else if (invoice.PaidAmount > 0)
            invoice.Status = InvoiceStatus.PartiallyPaid;

        _context.Payments.Add(payment);
        if (await _context.JournalEntries.AnyAsync(j =>
            j.SourceType == (invoice.InvoiceType == InvoiceType.Sales
                ? TransactionType.CustomerPayment
                : TransactionType.SupplierPayment)
            && j.SourceId == payment.PaymentNumber))
            throw new DomainException($"Payment {payment.PaymentNumber} is already posted.");

        // Auto-post payment journal entry
        var paymentType = invoice.InvoiceType == InvoiceType.Sales ? PaymentType.Receipt : PaymentType.Payment;
        var paymentTransactionType = paymentType == PaymentType.Receipt
            ? TransactionType.CustomerPayment
            : TransactionType.SupplierPayment;
        var cashAccount = await ResolveMappedAccount(_context, paymentTransactionType,
            PaymentAccountFallbackCode(paymentType, dto.Method), PaymentAccountMappingKeys(paymentType, dto.Method));

        if (invoice.InvoiceType == InvoiceType.Sales)
        {
            var arAccount = await ResolveMappedAccount(_context, TransactionType.CustomerPayment,
                AccountCodes.AccountsReceivable, AccountMappingKeys.CustomerPaymentAr,
                AccountMappingKeys.AccountsReceivable, AccountMappingKeys.LegacyAr);
            var je = new JournalEntry
            {
                JournalNo = NumberGenerator.GenerateJournalNo(),
                EntryDate = DateTime.UtcNow,
                Description = $"Payment received for {invoice.InvoiceNumber}",
                SourceType = TransactionType.CustomerPayment,
                SourceId = payment.PaymentNumber.ToString(),
                Status = JournalStatus.Posted,
                IsAutoPosted = true
            };
            je.Lines.Add(new JournalEntryLine { ChartOfAccountId = cashAccount.Id, Debit = dto.Amount, Credit = 0 });
            je.Lines.Add(new JournalEntryLine { ChartOfAccountId = arAccount.Id, Debit = 0, Credit = dto.Amount });
            _context.JournalEntries.Add(je);
        }
        else
        {
            var apAccount = await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                AccountCodes.AccountsPayable, AccountMappingKeys.SupplierPaymentAp,
                AccountMappingKeys.AccountsPayable, AccountMappingKeys.LegacyAp);
            var je = new JournalEntry
            {
                JournalNo = NumberGenerator.GenerateJournalNo(),
                EntryDate = DateTime.UtcNow,
                Description = $"Payment made for {invoice.InvoiceNumber}",
                SourceType = TransactionType.SupplierPayment,
                SourceId = payment.PaymentNumber,
                Status = JournalStatus.Posted,
                IsAutoPosted = true
            };
            je.Lines.Add(new JournalEntryLine { ChartOfAccountId = apAccount.Id, Debit = dto.Amount, Credit = 0 });
            je.Lines.Add(new JournalEntryLine { ChartOfAccountId = cashAccount.Id, Debit = 0, Credit = dto.Amount });
            _context.JournalEntries.Add(je);
        }

        await _context.SaveChangesAsync();
    }

    public async Task RecordPayment(RecordPaymentDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        await EnsurePeriodOpen(dto.PaymentDate, _context);

        if (dto.Amount <= 0) throw new DomainException("Payment amount must be positive.");
        if (dto.DiscountAmount < 0 || dto.FeeAmount < 0 || dto.WithholdingTaxAmount < 0 || dto.RoundingAdjustment < 0)
            throw new DomainException("Payment adjustments cannot be negative.");

        var isSupplierPayment = dto.PaymentType == PaymentType.Payment;
        if (!isSupplierPayment && (dto.DiscountAmount > 0 || dto.FeeAmount > 0 ||
            dto.WithholdingTaxAmount > 0 || dto.RoundingAdjustment > 0))
            throw new DomainException("Payment adjustments are only supported for supplier payments.");

        var invoiceId = dto.InvoiceId.HasValue && dto.InvoiceId.Value != Guid.Empty ? dto.InvoiceId : null;
        if (!invoiceId.HasValue && (dto.DiscountAmount > 0 || dto.WithholdingTaxAmount > 0))
            throw new DomainException("Discounts and withholding tax require an invoice.");

        Invoice? invoice = null;
        if (invoiceId.HasValue)
        {
            invoice = await _context.Invoices.FindAsync(invoiceId.Value)
                ?? throw new EntityNotFoundException("Invoice", invoiceId.Value);
            var expectedType = isSupplierPayment ? InvoiceType.Purchase : InvoiceType.Sales;
            if (invoice.InvoiceType != expectedType)
                throw new DomainException("The selected invoice does not match the payment type.");

            var appliedAmount = dto.Amount + (isSupplierPayment
                ? dto.DiscountAmount + dto.WithholdingTaxAmount
                : 0);
            if (appliedAmount > invoice.BalanceDue)
                throw new DomainException("Payment and adjustments exceed the invoice balance due.");

            invoice.PaidAmount += appliedAmount;
            if (invoice.BalanceDue <= 0)
                invoice.Status = InvoiceStatus.Paid;
            else if (invoice.PaidAmount > 0)
                invoice.Status = InvoiceStatus.PartiallyPaid;
        }

        var payment = new Payment
        {
            PaymentNumber = dto.PaymentType == PaymentType.Payment
                ? NumberGenerator.GenerateCode("Pay")
                : NumberGenerator.GenerateCode("Rec"),
            PaymentType = dto.PaymentType,
            InvoiceId = invoiceId,
            CustomerId = dto.CustomerId,
            SupplierId = dto.SupplierId,
            Amount = dto.Amount,
            PaymentDate = dto.PaymentDate,
            PaymentMethod = dto.PaymentMethod,
            PaymentMediaName = dto.PaymentMediaName,
            AccountName = dto.AccountName,
            AccountNumber = dto.AccountNumber,
            CheckOrCardNumber = dto.CheckOrCardNumber,
            Reference = dto.Reference,
            Notes = dto.Notes
        };
        _context.Payments.Add(payment);

        var paymentTransactionType = isSupplierPayment
            ? TransactionType.SupplierPayment
            : TransactionType.CustomerPayment;
        var paymentAccount = await ResolveMappedAccount(_context, paymentTransactionType,
            PaymentAccountFallbackCode(dto.PaymentType, dto.PaymentMethod),
            PaymentAccountMappingKeys(dto.PaymentType, dto.PaymentMethod));

        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = dto.PaymentDate,
            Description = $"{dto.PaymentType}: {payment.PaymentNumber}",
            SourceType = paymentTransactionType,
            SourceId = payment.PaymentNumber,
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };

        if (isSupplierPayment)
        {
            var discountAccount = dto.DiscountAmount > 0
                ? await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.PurchaseDiscountReceived, AccountMappingKeys.SupplierPaymentDiscount,
                    AccountMappingKeys.PurchaseDiscount, AccountMappingKeys.LegacyExpense)
                : null;
            var withholdingAccount = dto.WithholdingTaxAmount > 0
                ? await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.WithholdingTaxPayable, AccountMappingKeys.SupplierPaymentWithholdingTax,
                    AccountMappingKeys.WithholdingTaxPayable)
                : null;
            var feeAccount = dto.FeeAmount > 0
                ? await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.BankCharges, AccountMappingKeys.SupplierPaymentFee,
                    AccountMappingKeys.BankCharges, AccountMappingKeys.ExpenseBankCharges)
                : null;
            var roundingAccount = dto.RoundingAdjustment > 0
                ? await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.PurchaseRoundingAdjustment, AccountMappingKeys.SupplierPaymentRounding,
                    AccountMappingKeys.PurchaseRounding, AccountMappingKeys.LegacyExpense)
                : null;

            if (invoiceId.HasValue)
            {
                var apAccount = await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.AccountsPayable, AccountMappingKeys.SupplierPaymentAp,
                    AccountMappingKeys.AccountsPayable, AccountMappingKeys.LegacyAp);
                entry.Lines.Add(new JournalEntryLine
                {
                    ChartOfAccountId = apAccount.Id,
                    Debit = dto.Amount + dto.DiscountAmount + dto.WithholdingTaxAmount,
                    Credit = 0,
                    Description = "Accounts payable settlement"
                });
            }
            else
            {
                var advanceAccount = await ResolveMappedAccount(_context, TransactionType.SupplierPayment,
                    AccountCodes.SupplierAdvance, AccountMappingKeys.SupplierAdvance);
                entry.Lines.Add(new JournalEntryLine
                {
                    ChartOfAccountId = advanceAccount.Id,
                    Debit = dto.Amount,
                    Credit = 0,
                    Description = "Supplier advance"
                });
            }

            entry.Lines.Add(new JournalEntryLine
            {
                ChartOfAccountId = paymentAccount.Id,
                Debit = 0,
                Credit = dto.Amount,
                Description = "Payment settlement"
            });
            if (discountAccount != null)
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = discountAccount.Id, Debit = 0, Credit = dto.DiscountAmount, Description = "Purchase discount received" });
            if (withholdingAccount != null)
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = withholdingAccount.Id, Debit = 0, Credit = dto.WithholdingTaxAmount, Description = "Withholding tax payable" });
            if (feeAccount != null)
            {
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = feeAccount.Id, Debit = dto.FeeAmount, Credit = 0, Description = "Payment processing fee" });
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = paymentAccount.Id, Debit = 0, Credit = dto.FeeAmount, Description = "Payment processing fee" });
            }
            if (roundingAccount != null)
            {
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = roundingAccount.Id, Debit = dto.RoundingAdjustment, Credit = 0, Description = "Purchase rounding adjustment" });
                entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = paymentAccount.Id, Debit = 0, Credit = dto.RoundingAdjustment, Description = "Purchase rounding adjustment" });
            }
        }
        else
        {
            var receiptAccount = invoiceId.HasValue
                ? await ResolveMappedAccount(_context, TransactionType.CustomerPayment,
                    AccountCodes.AccountsReceivable, AccountMappingKeys.CustomerPaymentAr,
                    AccountMappingKeys.AccountsReceivable, AccountMappingKeys.LegacyAr)
                : await ResolveMappedAccount(_context, TransactionType.CustomerPayment,
                    AccountCodes.CustomerAdvance, AccountMappingKeys.CustomerAdvance);
            entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = paymentAccount.Id, Debit = dto.Amount, Credit = 0, Description = "Payment received" });
            entry.Lines.Add(new JournalEntryLine
            {
                ChartOfAccountId = receiptAccount.Id,
                Debit = 0,
                Credit = dto.Amount,
                Description = invoiceId.HasValue ? "Accounts receivable settlement" : "Customer advance"
            });
        }

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync();
    }

    public async Task<List<AgingReportDto>> GetArAging()
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var invoices = await _context.Invoices
            .Include(i => i.Customer)
            .Where(i => i.InvoiceType == InvoiceType.Sales && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Cancelled)
            .ToListAsync();

        return invoices.Where(i => i.Customer != null)
            .GroupBy(i => new { i.CustomerId, i.Customer!.CustomerName })
            .Select(g =>
            {
                var current = g.Where(i => i.DueDate >= DateTime.UtcNow).Sum(i => i.BalanceDue);
                var d1to30 = g.Where(i => i.DueDate < DateTime.UtcNow && i.DueDate >= DateTime.UtcNow.AddDays(-30)).Sum(i => i.BalanceDue);
                var d31to60 = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-30) && i.DueDate >= DateTime.UtcNow.AddDays(-60)).Sum(i => i.BalanceDue);
                var d61to90 = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-60) && i.DueDate >= DateTime.UtcNow.AddDays(-90)).Sum(i => i.BalanceDue);
                var d90plus = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-90)).Sum(i => i.BalanceDue);
                return new AgingReportDto(g.Key.CustomerName, g.Key.CustomerId!.Value, current, d1to30, d31to60, d61to90, d90plus, current + d1to30 + d31to60 + d61to90 + d90plus);
            }).ToList();
    }

    public async Task<List<AgingReportDto>> GetApAging()
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var invoices = await _context.Invoices
            .Include(i => i.Supplier)
            .Where(i => i.InvoiceType == InvoiceType.Purchase && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Cancelled)
            .ToListAsync();

        return invoices.Where(i => i.Supplier != null)
            .GroupBy(i => new { i.SupplierId, i.Supplier!.SupplierName })
            .Select(g =>
            {
                var current = g.Where(i => i.DueDate >= DateTime.UtcNow).Sum(i => i.BalanceDue);
                var d1to30 = g.Where(i => i.DueDate < DateTime.UtcNow && i.DueDate >= DateTime.UtcNow.AddDays(-30)).Sum(i => i.BalanceDue);
                var d31to60 = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-30) && i.DueDate >= DateTime.UtcNow.AddDays(-60)).Sum(i => i.BalanceDue);
                var d61to90 = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-60) && i.DueDate >= DateTime.UtcNow.AddDays(-90)).Sum(i => i.BalanceDue);
                var d90plus = g.Where(i => i.DueDate < DateTime.UtcNow.AddDays(-90)).Sum(i => i.BalanceDue);
                return new AgingReportDto(g.Key.SupplierName, g.Key.SupplierId!.Value, current, d1to30, d31to60, d61to90, d90plus, current + d1to30 + d31to60 + d61to90 + d90plus);
            }).ToList();
    }

    private static async Task<bool> AccountHierarchyCreatesCycle(Guid accountId, Guid parentId,
        ApplicationDbContext context)
    {
        var currentId = parentId;
        var visited = new HashSet<Guid>();
        while (currentId != Guid.Empty && visited.Add(currentId))
        {
            if (currentId == accountId)
                return true;
            var current = await context.ChartOfAccounts.FindAsync(currentId);
            if (current?.ParentAccountId == null)
                break;
            currentId = current.ParentAccountId.Value;
        }
        return false;
    }

    private static async Task EnsurePeriodOpen(DateTime entryDate, ApplicationDbContext context)
    {
        var date = entryDate.Date;
        var closed = await context.AccountingPeriods
            .AnyAsync(p => p.IsClosed && p.StartDate <= date && p.EndDate >= date);
        if (closed)
            throw new DomainException("The accounting period containing this date is closed.");
    }

    private static string[] PaymentAccountMappingKeys(PaymentType paymentType, PaymentMethod paymentMethod)
    {
        var isReceipt = paymentType == PaymentType.Receipt;
        var specificKey = paymentMethod switch
        {
            PaymentMethod.Cash => isReceipt
                ? AccountMappingKeys.CustomerPaymentCash
                : AccountMappingKeys.SupplierPaymentCash,
            PaymentMethod.Bkash or PaymentMethod.Nagad => isReceipt
                ? AccountMappingKeys.CustomerPaymentMobile
                : AccountMappingKeys.SupplierPaymentMobile,
            _ => isReceipt
                ? AccountMappingKeys.CustomerPaymentBank
                : AccountMappingKeys.SupplierPaymentBank
        };

        return paymentMethod switch
        {
            PaymentMethod.Cash => [specificKey, AccountMappingKeys.CashDefault, AccountMappingKeys.LegacyCash],
            PaymentMethod.Bkash or PaymentMethod.Nagad => isReceipt
                ? [specificKey, AccountMappingKeys.CustomerPaymentMobile, AccountMappingKeys.BankDefault]
                : [specificKey, AccountMappingKeys.SupplierPaymentMobile, AccountMappingKeys.BankDefault],
            _ => [specificKey, isReceipt ? AccountMappingKeys.CustomerPaymentBank : AccountMappingKeys.SupplierPaymentBank, AccountMappingKeys.BankDefault]
        };
    }

    private static string PaymentAccountFallbackCode(PaymentType paymentType, PaymentMethod paymentMethod)
        => paymentMethod switch
        {
            PaymentMethod.Cash => AccountCodes.Cash,
            PaymentMethod.Bkash or PaymentMethod.Nagad => AccountCodes.MobileWallet,
            _ => AccountCodes.Bank
        };

    private static async Task<ChartOfAccount> ResolveMappedAccount(ApplicationDbContext context,
        TransactionType transactionType, string fallbackCode, params string[] mappingKeys)
    {
        var account = await FindMappedAccount(context, transactionType, mappingKeys);
        return account ?? await GetAccountByCode(fallbackCode, context);
    }

    private static async Task<ChartOfAccount?> ResolveOptionalMappedAccount(ApplicationDbContext context,
        TransactionType transactionType, string fallbackCode, params string[] mappingKeys)
    {
        var account = await FindMappedAccount(context, transactionType, mappingKeys);
        return account ?? await GetOptionalAccountByCode(fallbackCode, context);
    }

    private static async Task<ChartOfAccount?> FindMappedAccount(ApplicationDbContext context,
        TransactionType transactionType, params string[] mappingKeys)
    {
        var keys = mappingKeys
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Select(k => k.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (keys.Count == 0)
            return null;

        var normalized = keys.Select(k => k.ToUpperInvariant()).ToList();
        var mappings = await context.AccountMappings
            .Include(m => m.ChartOfAccount)
            .Where(m => m.IsActive
                && m.TransactionType == transactionType
                && normalized.Contains(m.MappingKey.ToUpper()))
            .ToListAsync();

        foreach (var key in keys)
        {
            var match = mappings.FirstOrDefault(m =>
                string.Equals(m.MappingKey, key, StringComparison.OrdinalIgnoreCase)
                && m.ChartOfAccount is { IsActive: true, IsPostable: true });
            if (match?.ChartOfAccount != null)
                return match.ChartOfAccount;
        }

        return null;
    }

    private static async Task<ChartOfAccount?> GetOptionalAccountByCode(string code, ApplicationDbContext context)
        => await context.ChartOfAccounts.FirstOrDefaultAsync(a => a.Code == code && a.IsActive);

    private static async Task PostSimpleAdjustmentAsync(ApplicationDbContext context, string sourceId,
        TransactionType sourceType, string debitFallbackCode, string debitMappingKey,
        string creditFallbackCode, string creditMappingKey, decimal amount, string description)
    {
        if (amount <= 0) throw new DomainException($"{description} amount must be positive.");
        if (await context.JournalEntries.AnyAsync(j => j.SourceType == sourceType && j.SourceId == sourceId))
            throw new DomainException($"{description} {sourceId} is already posted.");

        var debit = await ResolveMappedAccount(context, sourceType, debitFallbackCode, debitMappingKey);
        var credit = await ResolveMappedAccount(context, sourceType, creditFallbackCode, creditMappingKey);
        var entry = new JournalEntry
        {
            JournalNo = NumberGenerator.GenerateJournalNo(),
            EntryDate = DateTime.UtcNow,
            Description = $"Auto-post: {description} {sourceId}",
            SourceType = sourceType,
            SourceId = sourceId,
            Status = JournalStatus.Posted,
            IsAutoPosted = true
        };
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = debit.Id, Debit = amount, Credit = 0, Description = description });
        entry.Lines.Add(new JournalEntryLine { ChartOfAccountId = credit.Id, Debit = 0, Credit = amount, Description = "Counter-account" });
        context.JournalEntries.Add(entry);
        await context.SaveChangesAsync();
    }

    private static async Task<ChartOfAccount> GetAccountByCode(string code, ApplicationDbContext _context)
    {
        return await _context.ChartOfAccounts.FirstOrDefaultAsync(a => a.Code == code)
            ?? throw new DomainException($"System account {code} not found. Please run seed data.");
    }

    /// <summary>
    /// Journal lines for the ledger screen. Replaces a query the page ran against its own scoped
    /// context, which had to include the entry and account graphs before it could project.
    /// </summary>
    public async Task<List<GeneralLedgerLineDto>> GetGeneralLedgerLines(Guid? accountId, DateTime? from, DateTime? to)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var query = _context.JournalEntryLines
            .Where(l => l.JournalEntry.Status == JournalStatus.Posted)
            .AsQueryable();

        if (accountId.HasValue)
            query = query.Where(l => l.ChartOfAccountId == accountId.Value);
        if (from.HasValue)
            query = query.Where(l => l.JournalEntry.EntryDate >= from.Value);
        if (to.HasValue)
            query = query.Where(l => l.JournalEntry.EntryDate < to.Value.Date.AddDays(1));

        return await query
            .OrderBy(l => l.JournalEntry.EntryDate)
            .ThenBy(l => l.JournalEntry.JournalNo)
            .Select(l => new GeneralLedgerLineDto(
                l.JournalEntry.EntryDate,
                l.JournalEntry.JournalNo,
                l.ChartOfAccount.Code,
                l.ChartOfAccount.Name,
                l.JournalEntry.Description,
                l.Debit,
                l.Credit))
            .ToListAsync();
    }

    public async Task<List<PaymentListItemDto>> GetRecentPayments(int count)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        return await _context.Payments
            .AsNoTracking()
            .OrderByDescending(p => p.PaymentDate)
            .Take(count)
            .Select(p => new PaymentListItemDto(
                p.Id,
                p.PaymentNumber,
                p.PaymentDate,
                p.PaymentType,
                p.PaymentMethod,
                p.Status,
                p.Amount,
                p.Reference,
                p.Notes,
                p.PaymentMediaName,
                p.AccountName,
                p.AccountNumber,
                p.CheckOrCardNumber,
                p.InvoiceId,
                p.Invoice != null ? p.Invoice.InvoiceNumber : null,
                p.Customer != null ? p.Customer.CustomerName : p.Supplier != null ? p.Supplier.SupplierName : ""))
            .ToListAsync();
    }

    public async Task<List<(string id, string Name)>> GetPaymentsBySource(TransactionType type)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        switch (type)
        {
            case TransactionType.SalesInvoice:
                return (await _context.Payments
                        .AsNoTracking().Include(x => x.Invoice)
                        .Where(i => i.Invoice != null && i.Invoice.InvoiceType == InvoiceType.Sales)
                        .OrderByDescending(i => i.PaymentDate)
                        .Select(i => new { i.Id, i.Invoice.InvoiceNumber })
                        .ToListAsync())
                    .Select(x => (x.InvoiceNumber, x.InvoiceNumber))
                    .ToList();

            case TransactionType.PurchaseInvoice:
                return (await _context.Payments
                        .AsNoTracking().Include(x => x.Invoice)
                        .Where(i => i.Invoice != null && i.Invoice.InvoiceType == InvoiceType.Purchase)
                        .OrderByDescending(i => i.PaymentDate)
                        .Select(i => new { i.Id, i.Invoice.InvoiceNumber })
                        .ToListAsync())
                    .Select(x => (x.Id.ToString(), x.InvoiceNumber))
                    .ToList();

            case TransactionType.CustomerPayment:
                return (await _context.Payments
                        .AsNoTracking()
                        .Where(p => p.PaymentType == PaymentType.Receipt && p.Invoice == null)
                        .OrderByDescending(p => p.PaymentDate)
                        .Select(p => new { p.Id, p.PaymentNumber })
                        .ToListAsync())
                    .Select(x => (x.Id.ToString(), x.PaymentNumber))
                    .ToList();

            case TransactionType.SupplierPayment:
                return (await _context.Payments
                        .AsNoTracking()
                        .Where(p => p.PaymentType == PaymentType.Payment && p.Invoice == null)
                        .OrderByDescending(p => p.PaymentDate)
                        .Select(p => new { p.Id, p.PaymentNumber })
                        .ToListAsync())
                    .Select(x => (x.Id.ToString(), x.PaymentNumber))
                    .ToList();

            //case TransactionType.SalesReturn:
            //    return (await _context.SalesReturns
            //            .AsNoTracking()
            //            .OrderByDescending(r => r.ReturnDate)
            //            .Select(r => new { r.Id, r.ReturnNumber })
            //            .ToListAsync())
            //        .Select(x => (x.Id.ToString(), x.ReturnNumber))
            //        .ToList();

            //case TransactionType.PurchaseReturn:
            //    return (await _context.PurchaseReturns
            //            .AsNoTracking()
            //            .OrderByDescending(r => r.ReturnDate)
            //            .Select(r => new { r.Id, r.ReturnNumber })
            //            .ToListAsync())
            //        .Select(x => (x.Id.ToString(), x.ReturnNumber))
            //        .ToList();

            case TransactionType.CreditNote:
                return (await _context.CreditNotes
                        .AsNoTracking()
                        .OrderByDescending(n => n.CreatedAt)
                        .Select(n => new { n.CreditNoteNumber, n.Id })
                        .ToListAsync())
                    .Select(x => (x.CreditNoteNumber, x.CreditNoteNumber))
                    .ToList();

            case TransactionType.DebitNote:
                return (await _context.DebitNotes
                        .AsNoTracking()
                        .OrderByDescending(n => n.CreatedAt)
                        .Select(n => new { n.Id, n.DebitNoteNumber })
                        .ToListAsync())
                    .Select(x => (x.DebitNoteNumber, x.DebitNoteNumber))
                    .ToList();

            case TransactionType.Expense:
            case TransactionType.JournalEntry:
            default:
                return new List<(string id, string Name)>();
        }
    }

    public async Task<PaymentListItemDto?> GetPaymentListItemAsync(Guid id)
    {
        await using var context = await _dbFactory.CreateDbContextAsync();

        return await context.Payments
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PaymentListItemDto(
                p.Id,
                p.PaymentNumber,
                p.PaymentDate,
                p.PaymentType,
                p.PaymentMethod,
                p.Status,
                p.Amount,
                p.Reference,
                p.Notes,
                p.PaymentMediaName,
                p.AccountName,
                p.AccountNumber,
                p.CheckOrCardNumber,
                p.InvoiceId,
                p.Invoice != null ? p.Invoice.InvoiceNumber : null,
                p.Customer != null ? p.Customer.CustomerName : p.Supplier != null ? p.Supplier.SupplierName : ""))
            .FirstOrDefaultAsync();
    }

    public async Task<CustomerLedgerDto> GetCustomerLedger(Guid? customerId, DateTime? from, DateTime? to)
    {
        await using var context = await _dbFactory.CreateDbContextAsync();

        var fromDate = from?.Date;
        var toExclusive = to?.Date.AddDays(1);

        var invoiceQuery = context.Invoices.AsNoTracking()
            .Where(i => i.InvoiceType == InvoiceType.Sales
                        && i.CustomerId != null
                        && i.Status != InvoiceStatus.Cancelled);
        var paymentQuery = context.Payments.AsNoTracking()
            .Where(p => p.CustomerId != null
                        && p.PaymentType == PaymentType.Receipt
                        && p.Status == PaymentStatus.Completed);
        var creditQuery = context.CreditNotes.AsNoTracking()
            .Where(c => (c.Status == CreditNoteStatus.Approved || c.Status == CreditNoteStatus.Applied)
                        && c.Invoice.InvoiceType == InvoiceType.Sales
                        && c.Invoice.CustomerId != null);

        if (customerId.HasValue)
        {
            invoiceQuery = invoiceQuery.Where(i => i.CustomerId == customerId.Value);
            paymentQuery = paymentQuery.Where(p => p.CustomerId == customerId.Value);
            creditQuery = creditQuery.Where(c => c.Invoice.CustomerId == customerId.Value);
        }

        var customerNames = await context.Customers.AsNoTracking()
            .Where(c => !customerId.HasValue || c.Id == customerId.Value)
            .Select(c => new { c.Id, c.CustomerName })
            .ToDictionaryAsync(c => c.Id, c => c.CustomerName);

        var windowInvoices = invoiceQuery;
        var windowPayments = paymentQuery;
        var windowCredits = creditQuery;
        if (fromDate.HasValue)
        {
            windowInvoices = windowInvoices.Where(i => i.InvoiceDate >= fromDate.Value);
            windowPayments = windowPayments.Where(p => p.PaymentDate >= fromDate.Value);
            windowCredits = windowCredits.Where(c => c.Date >= fromDate.Value);
        }
        if (toExclusive.HasValue)
        {
            windowInvoices = windowInvoices.Where(i => i.InvoiceDate < toExclusive.Value);
            windowPayments = windowPayments.Where(p => p.PaymentDate < toExclusive.Value);
            windowCredits = windowCredits.Where(c => c.Date < toExclusive.Value);
        }

        var raw = new List<(Guid Id, DateTime Date, int SortOrder, Guid CustomerId, string Type, string Reference, decimal Debit, decimal Credit)>();

        foreach (var invoice in await windowInvoices
            .Select(i => new { i.Id, i.InvoiceDate, CustomerId = i.CustomerId!.Value, i.InvoiceNumber, i.TotalAmount, i.InvoiceType })
            .ToListAsync())
        {
            raw.Add((invoice.Id, invoice.InvoiceDate, 0, invoice.CustomerId, invoice.InvoiceType.ToString(), invoice.InvoiceNumber, invoice.TotalAmount, 0m));
        }

        foreach (var payment in await windowPayments
            .Select(p => new { p.Id, p.PaymentDate, CustomerId = p.CustomerId!.Value, p.PaymentNumber, p.InvoiceId, p.Amount,p.PaymentType })
            .ToListAsync())
        {
            var direct = !payment.InvoiceId.HasValue;
            raw.Add((payment.Id, payment.PaymentDate, direct ? 3 : 2, payment.CustomerId,
                direct ? "Direct Receipt" : payment.PaymentType.ToString(), payment.PaymentNumber, 0m, payment.Amount));
        }

        foreach (var credit in await windowCredits
            .Select(c => new { c.Id, c.Date, CustomerId = c.Invoice.CustomerId!.Value, c.CreditNoteNumber, c.Amount })
            .ToListAsync())
        {
            raw.Add((credit.Id, credit.Date, 1, credit.CustomerId, "Credit Note", credit.CreditNoteNumber, 0m, credit.Amount));
        }

        var lines = new List<CustomerLedgerLineDto>();
        foreach (var group in raw.GroupBy(r => r.CustomerId))
        {
            var balance = 0m;
            foreach (var entry in group.OrderBy(r => r.Date).ThenBy(r => r.SortOrder).ThenBy(r => r.Reference))
            {
                balance += entry.Debit - entry.Credit;
                lines.Add(new CustomerLedgerLineDto(
                    entry.Id,
                    entry.CustomerId,
                    customerNames.GetValueOrDefault(entry.CustomerId, "Customer"),
                    entry.Date,
                    entry.Type,
                    entry.Reference,
                    entry.Debit,
                    entry.Credit,
                    balance));
            }
        }

        var orderedLines = lines
            .OrderBy(l => l.Date)
            .ThenBy(l => l.CustomerName)
            .ThenBy(l => l.Reference)
            .ToList();
        var totalDebits = orderedLines.Sum(l => l.Debit);
        var totalCredits = orderedLines.Sum(l => l.Credit);

        return new CustomerLedgerDto(fromDate, to?.Date, orderedLines,
            totalDebits, totalCredits, totalDebits - totalCredits);
    }

    public async Task<SupplierLedgerDto> GetSupplierLedger(Guid? supplierId, DateTime? from, DateTime? to)
    {
        await using var context = await _dbFactory.CreateDbContextAsync();

        var fromDate = from?.Date;
        var toExclusive = to?.Date.AddDays(1);

        var invoiceQuery = context.Invoices.AsNoTracking()
            .Where(i => i.InvoiceType == InvoiceType.Purchase
                        && i.SupplierId != null
                        && i.Status != InvoiceStatus.Cancelled);

        var paymentQuery = context.Payments.AsNoTracking()
            .Where(p => p.SupplierId != null
                        && p.PaymentType == PaymentType.Payment
                        && p.Status == PaymentStatus.Completed);

        var debitQuery = context.DebitNotes.AsNoTracking()
            .Where(d => (d.Status == DebitNoteStatus.Approved || d.Status == DebitNoteStatus.Applied)
                        && d.Invoice.InvoiceType == InvoiceType.Purchase
                        && d.Invoice.SupplierId != null);

        if (supplierId.HasValue)
        {
            invoiceQuery = invoiceQuery.Where(i => i.SupplierId == supplierId.Value);
            paymentQuery = paymentQuery.Where(p => p.SupplierId == supplierId.Value);
            debitQuery = debitQuery.Where(d => d.Invoice.SupplierId == supplierId.Value);
        }

        var supplierNames = await context.Suppliers.AsNoTracking()
            .Where(s => !supplierId.HasValue || s.Id == supplierId.Value)
            .Select(s => new { s.Id, s.SupplierName })
            .ToDictionaryAsync(s => s.Id, s => s.SupplierName);

        var windowInvoices = invoiceQuery;
        var windowPayments = paymentQuery;
        var windowDebits = debitQuery;
        if (fromDate.HasValue)
        {
            windowInvoices = windowInvoices.Where(i => i.InvoiceDate >= fromDate.Value);
            windowPayments = windowPayments.Where(p => p.PaymentDate >= fromDate.Value);
            windowDebits = windowDebits.Where(d => d.Date >= fromDate.Value);
        }
        if (toExclusive.HasValue)
        {
            windowInvoices = windowInvoices.Where(i => i.InvoiceDate < toExclusive.Value);
            windowPayments = windowPayments.Where(p => p.PaymentDate < toExclusive.Value);
            windowDebits = windowDebits.Where(d => d.Date < toExclusive.Value);
        }

        var raw = new List<(Guid Id, DateTime Date, int SortOrder, Guid SupplierId, string Type, string Reference, decimal Debit, decimal Credit)>();

        foreach (var invoice in await windowInvoices
            .Select(i => new { i.Id, i.InvoiceDate, SupplierId = i.SupplierId!.Value, i.InvoiceNumber, i.TotalAmount, i.InvoiceType })
            .ToListAsync())
        {
            raw.Add((invoice.Id, invoice.InvoiceDate, 0, invoice.SupplierId, invoice.InvoiceType.ToString(), invoice.InvoiceNumber, 0m, invoice.TotalAmount));
        }

        foreach (var payment in await windowPayments
            .Select(p => new { p.Id, p.PaymentDate, SupplierId = p.SupplierId!.Value, p.PaymentNumber, p.InvoiceId, p.Amount,p.PaymentType })
            .ToListAsync())
        {
            var direct = !payment.InvoiceId.HasValue;
            raw.Add((payment.Id, payment.PaymentDate, direct ? 3 : 2, payment.SupplierId,
                direct ? "Direct Payment" : "Payment", payment.PaymentNumber, payment.Amount, 0m));
        }

        foreach (var debit in await windowDebits
            .Select(d => new { d.Id, d.Date, SupplierId = d.Invoice.SupplierId!.Value, d.DebitNoteNumber, d.Amount })
            .ToListAsync())
        {
            raw.Add((debit.Id, debit.Date, 1, debit.SupplierId, "Debit Note", debit.DebitNoteNumber, debit.Amount, 0m));
        }

        var lines = new List<SupplierLedgerLineDto>();
        foreach (var group in raw.GroupBy(r => r.SupplierId))
        {
            var balance = 0m;
            foreach (var entry in group.OrderBy(r => r.Date).ThenBy(r => r.SortOrder).ThenBy(r => r.Reference))
            {
                balance += entry.Credit - entry.Debit;
                lines.Add(new SupplierLedgerLineDto(
                    entry.Id,
                    entry.SupplierId,
                    supplierNames.GetValueOrDefault(entry.SupplierId, "Supplier"),
                    entry.Date,
                    entry.Type,
                    entry.Reference,
                    entry.Debit,
                    entry.Credit,
                    balance));
            }
        }

        var orderedLines = lines
            .OrderBy(l => l.Date)
            .ThenBy(l => l.SupplierName)
            .ThenBy(l => l.Reference)
            .ToList();
        var totalDebits = orderedLines.Sum(l => l.Debit);
        var totalCredits = orderedLines.Sum(l => l.Credit);

        return new SupplierLedgerDto(fromDate, to?.Date, orderedLines,
            totalDebits, totalCredits, totalCredits - totalDebits);
    }

    /// <summary>
    /// Invoices and receipts for one customer over a window. The statement screen ran both
    /// queries against its own context; the running-balance and chart work stays in the page.
    /// </summary>
    public async Task<CustomerStatementDto> GetCustomerStatement(Guid customerId, DateTime from, DateTime to)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var invoices = await _context.Invoices
            .Where(i => i.CustomerId == customerId && i.InvoiceDate >= from && i.InvoiceDate < to)
            .OrderBy(i => i.InvoiceDate)
            .AsNoTracking()
            .Select(i => new StatementInvoiceRowDto(i.Id, i.InvoiceNumber, i.InvoiceDate, i.TotalAmount, i.PaidAmount, i.IsInitialInvoice,i.InvoiceType))
            .ToListAsync();

        var payments = await _context.Payments
            .Where(p => p.CustomerId == customerId && p.PaymentDate >= from && p.PaymentDate < to)
            .OrderBy(p => p.PaymentDate)
            .AsNoTracking()
            .Select(p => new StatementPaymentRowDto(p.Id, p.PaymentNumber, p.PaymentDate, p.Amount, p.PaymentType))
            .ToListAsync();

        return new CustomerStatementDto(invoices, payments);
    }
    public async Task<CustomerStatementDto> GetSupplierStatement(Guid supplierId, DateTime from, DateTime to)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();

        var invoices = await _context.Invoices
            .Where(i => i.SupplierId == supplierId && i.InvoiceDate >= from && i.InvoiceDate < to)
            .OrderBy(i => i.InvoiceDate)
            .AsNoTracking()
            .Select(i => new StatementInvoiceRowDto(i.Id, i.InvoiceNumber, i.InvoiceDate, i.TotalAmount, i.PaidAmount, i.IsInitialInvoice, i.InvoiceType))
            .ToListAsync();

        var payments = await _context.Payments
            .Where(p => p.SupplierId == supplierId && p.PaymentDate >= from && p.PaymentDate < to)
            .OrderBy(p => p.PaymentDate)
            .AsNoTracking()
            .Select(p => new StatementPaymentRowDto(p.Id, p.PaymentNumber, p.PaymentDate, p.Amount, p.PaymentType))
            .ToListAsync();

        return new CustomerStatementDto(invoices, payments);
    }

    private static async Task<( decimal Debit, decimal Credit, decimal Balance )> GetAccountBalance(Guid accountId, ApplicationDbContext _context)
    {
        var lines = await _context.JournalEntryLines
            .Include(l => l.JournalEntry)
            .Where(l => l.ChartOfAccountId == accountId
                && l.JournalEntry.Status == JournalStatus.Posted)
            .ToListAsync();

        var account = await _context.ChartOfAccounts.FindAsync(accountId);
        if (account == null) return (0, 0, 0);

        var normalBalance = account.AccountType is AccountType.Asset or AccountType.Expense
            ? NormalBalance.Debit
            : NormalBalance.Credit;
        //if (account.IsContraAccount)
        //    normalBalance = normalBalance == NormalBalance.Debit
        //        ? NormalBalance.Credit
        //        : NormalBalance.Debit;
        return normalBalance == NormalBalance.Debit
            ? (lines.Sum(l => l.Debit), lines.Sum(l => l.Credit), lines.Sum(l => l.Debit - l.Credit) )
            : (lines.Sum(l => l.Debit), lines.Sum(l => l.Credit), lines.Sum(l => l.Credit - l.Debit));
    }
}

