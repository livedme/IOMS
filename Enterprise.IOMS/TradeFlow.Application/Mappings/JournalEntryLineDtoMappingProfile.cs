using AutoMapper;
using TradeFlow.Application.DTOs;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Mappings;

public class JournalEntryLineDtoMappingProfile : Profile
{
    public JournalEntryLineDtoMappingProfile()
    {
        CreateMap<JournalEntryLine, JournalEntryLineDto>()
            .ConstructUsing(s => new JournalEntryLineDto(
                s.Id,
                s.ChartOfAccountId,
                s.ChartOfAccount != null ? s.ChartOfAccount.Code : string.Empty,
                s.ChartOfAccount != null ? s.ChartOfAccount.Name : string.Empty,
                s.Debit,
                s.Credit,
                s.Description,
                s.CustomerId,
                s.SupplierId));
    }
}
