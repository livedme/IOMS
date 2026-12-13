using System;
using System.Collections.Generic;
using System.Text;
using TradeFlow.Domain.Enums;
using TradeFlow.Shared.Helpers;

namespace TradeFlow.Application.DTOs
{

    public class AccountModelDto
    {
        public Guid? Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public AccountType AccountType { get; set; }
        public Guid? ParentAccountId { get; set; }
        public string? ParentAccountName { get; set; }
        public bool? IsActive { get; set; }
        public bool? IsSystemAccount { get; set; }
        public bool? IsPostable { get; set; }
        public NormalBalance NormalBalance { get; set; }
        public bool? IsContraAccount { get; set; }
        public Guid? CurrencyId { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
        public decimal? Balance { get; set; }
        public string? Description { get; set; }
        public List<AccountModelDto> ChildAccounts { get; set; } = new List<AccountModelDto>();
    }

    public record AccountMappingDto(
        Guid Id,
        TransactionType TransactionType,
        string MappingKey,
        Guid ChartOfAccountId,
        string AccountCode,
        string AccountName,
        bool IsActive);

    public record SaveAccountMappingDto(
        Guid? Id,
        TransactionType TransactionType,
        string MappingKey,
        Guid ChartOfAccountId,
        bool IsActive);

    //Accounting
    //public record AccountDto(Guid Id, string Code, string Name, AccountType AccountType,
    //    Guid? ParentAccountId, string? ParentAccountName, bool IsActive, bool IsSystemAccount,
    //    string? Description, decimal Balance);

    //public record CreateAccountDto(string Code, string Name, AccountType AccountType,
    //    Guid? ParentAccountId, string? Description);

    public record JournalEntryDto(Guid Id, string JournalNo, DateTime EntryDate, string? Description,
        TransactionType SourceType, string? SourceId, bool IsAutoPosted, bool IsReversed, List<JournalEntryLineDto> Lines);

    public record JournalEntryLineDto(Guid Id, Guid ChartOfAccountId, string AccountCode, string AccountName,
        decimal Debit, decimal Credit, string? Description, Guid? CustomerId, Guid? SupplierId);

    public record CreateJournalEntryDto(DateTime EntryDate, string? Description,
        List<CreateJournalEntryLineDto> Lines, TransactionType SourceType = TransactionType.SalesInvoice,
        string? SourceId = null, JournalStatus Status = JournalStatus.Draft);

    public record CreateJournalEntryLineDto(Guid ChartOfAccountId, decimal Debit, decimal Credit, string? Description, Guid? CustomerId = null, Guid? SupplierId = null);

    public class CreateJournalEntryDtoModels
    {
        public string JournalNo { get; set; } = NumberGenerator.GenerateJournalNo();
        public DateTime? EntryDate { get; set; } = DateTime.Today;
        public string? Description { get; set; }
        public TransactionType SourceType { get; set; } = TransactionType.SalesInvoice; 
        public string SourceId { get; set; } // Invoice (Sales, Purchase), Payment (Customer, Supplier), Return (Sales, Purchase), Expense, Credit Note, Debit Note
        public JournalStatus Status { get; set; } = JournalStatus.Draft;
        public JournalLineDtoModels LineObj { get; set; } = new JournalLineDtoModels();
        public List<CreateJournalEntryLineDto> JournalLines { get; set; } = new List<CreateJournalEntryLineDto>();

        public class JournalLineDtoModels
        {
            public ControlDto AccountDdlControl { get; set; } = new ControlDto();
            public Guid ChartOfAccountId { get; set; }
            public string? Description { get; set; }
            public decimal Debit { get; set; }
            public decimal Credit { get; set; }
            public Guid? CustomerId { get; set; }
            public Guid? SupplierId { get; set; }
        }
    }
}

