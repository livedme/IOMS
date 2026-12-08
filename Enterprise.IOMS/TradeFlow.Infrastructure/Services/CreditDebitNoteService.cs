using TradeFlow.Application.DTOs;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;
using TradeFlow.Domain.Exceptions;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Shared.Helpers;
using Microsoft.EntityFrameworkCore;

namespace TradeFlow.Infrastructure.Services;

public class CreditDebitNoteService : ICreditDebitNoteService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly IAccountingService _accountingService;

    public CreditDebitNoteService(IDbContextFactory<ApplicationDbContext> dbFactory, IAccountingService accountingService)
    {
        _dbFactory = dbFactory;
        _accountingService = accountingService;
    }

    public async Task<List<CreditNoteDto>> GetCreditNotesForCustomer(Guid customerId)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        return await _context.CreditNotes
            .Include(c => c.Invoice)
            .Where(c => c.Invoice.CustomerId == customerId)
            .OrderByDescending(c => c.Date)
            .Select(c => new CreditNoteDto(c.Id, c.CreditNoteNumber, c.InvoiceId,
                c.Invoice.InvoiceNumber, c.Date, c.Amount, c.Reason, c.Status))
            .ToListAsync();
    }
    
    public async Task<List<DebitNoteDto>> GetDebitNotesForSupplier(Guid supplierId)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        return await _context.DebitNotes
            .Include(d => d.Invoice)
            .Where(d => d.Invoice.SupplierId == supplierId)
            .OrderByDescending(d => d.Date)
            .Select(d => new DebitNoteDto(d.Id, d.DebitNoteNumber, d.InvoiceId,
                d.Invoice.InvoiceNumber, d.Date, d.Amount, d.Reason, d.Status))
            .ToListAsync();
    }

    public async Task<List<CreditNoteDto>> GetCreditNotesForInvoice(Guid invoiceId)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        return await _context.CreditNotes
            .Include(c => c.Invoice)
            .Where(c => c.InvoiceId == invoiceId)
            .OrderByDescending(c => c.Date)
            .Select(c => new CreditNoteDto(c.Id, c.CreditNoteNumber, c.InvoiceId,
                c.Invoice.InvoiceNumber, c.Date, c.Amount, c.Reason, c.Status))
            .ToListAsync();
    }

    public async Task<List<DebitNoteDto>> GetDebitNotesForInvoice(Guid invoiceId)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        return await _context.DebitNotes
            .Include(d => d.Invoice)
            .Where(d => d.InvoiceId == invoiceId)
            .OrderByDescending(d => d.Date)
            .Select(d => new DebitNoteDto(d.Id, d.DebitNoteNumber, d.InvoiceId,
                d.Invoice.InvoiceNumber, d.Date, d.Amount, d.Reason, d.Status))
            .ToListAsync();
    }

    public async Task<PagedResult<CreditNoteDto>> GetCreditNotes(string? search, int page, int pageSize)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var query = _context.CreditNotes
            .Include(c => c.Invoice)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.CreditNoteNumber.Contains(search) || c.Invoice.InvoiceNumber.Contains(search));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(c => c.Date)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CreditNoteDto(c.Id, c.CreditNoteNumber, c.InvoiceId,
                c.Invoice.InvoiceNumber, c.Date, c.Amount, c.Reason, c.Status))
            .ToListAsync();

        return new PagedResult<CreditNoteDto>(items, total, page, pageSize);
    }

    public async Task<Guid> CreateCreditNote(CreateCreditNoteDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var invoice = await _context.Invoices.FindAsync(dto.InvoiceId)
            ?? throw new EntityNotFoundException("Invoice", dto.InvoiceId);

        var cn = new CreditNote
        {
            CreditNoteNumber = NumberGenerator.GenerateOrderNumber("CN"),
            InvoiceId = dto.InvoiceId,
            Amount = dto.Amount,
            Reason = dto.Reason,
            Status = CreditNoteStatus.Draft
        };

        _context.CreditNotes.Add(cn);
        await _context.SaveChangesAsync();
        return cn.Id;
    }

    public async Task ApproveCreditNote(Guid id)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var cn = await _context.CreditNotes
            .Include(c => c.Invoice)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new EntityNotFoundException("CreditNote", id);

        cn.Status = CreditNoteStatus.Approved;
        cn.Invoice.PaidAmount += cn.Amount;
        await _context.SaveChangesAsync();
        await _accountingService.AutoPostCreditNote(cn.CreditNoteNumber, cn.Amount);
    }

    public async Task<PagedResult<DebitNoteDto>> GetDebitNotes(string? search, int page, int pageSize)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var query = _context.DebitNotes
            .Include(d => d.Invoice)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.DebitNoteNumber.Contains(search) || d.Invoice.InvoiceNumber.Contains(search));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(d => d.Date)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new DebitNoteDto(d.Id, d.DebitNoteNumber, d.InvoiceId,
                d.Invoice.InvoiceNumber, d.Date, d.Amount, d.Reason, d.Status))
            .ToListAsync();

        return new PagedResult<DebitNoteDto>(items, total, page, pageSize);
    }

    public async Task<Guid> CreateDebitNote(CreateDebitNoteDto dto)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var invoice = await _context.Invoices.FindAsync(dto.InvoiceId)
            ?? throw new EntityNotFoundException("Invoice", dto.InvoiceId);

        var dn = new DebitNote
        {
            DebitNoteNumber = NumberGenerator.GenerateOrderNumber("DN"),
            InvoiceId = dto.InvoiceId,
            Amount = dto.Amount,
            Reason = dto.Reason,
            Status = DebitNoteStatus.Draft
        };
       // invoice.PaidAmount= invoice.PaidAmount+ dn.Amount; // Adjust the paid amount of the invoice when a debit note is created
        _context.DebitNotes.Add(dn);
        await _context.SaveChangesAsync();
        return dn.Id;
    }

    public async Task ApproveDebitNote(Guid id)
    {
        await using var _context = await _dbFactory.CreateDbContextAsync();
        var dn = await _context.DebitNotes
            .Include(d => d.Invoice)
            .FirstOrDefaultAsync(d => d.Id == id)
            ?? throw new EntityNotFoundException("DebitNote", id);

        dn.Status = DebitNoteStatus.Approved;
        dn.Invoice.PaidAmount += dn.Amount;
        await _context.SaveChangesAsync();
        await _accountingService.AutoPostDebitNote(dn.DebitNoteNumber, dn.Amount);
    }
}
