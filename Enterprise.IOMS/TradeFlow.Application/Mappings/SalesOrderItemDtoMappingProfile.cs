using AutoMapper;
using TradeFlow.Application.DTOs;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Mappings;

public class SalesOrderItemDtoMappingProfile : Profile
{
    public SalesOrderItemDtoMappingProfile()
    {
        CreateMap<SalesOrderItem, SalesOrderItemDto>()
            .ConstructUsing(s => new SalesOrderItemDto(
                s.Id,
                s.SalesOrder.Id,
                s.SalesOrder.OrderNumber,
                s.SalesOrder.CustomerId,
                s.ProductId,
                s.Product != null ? s.Product.Name : string.Empty,
                s.Product != null ? s.Product.SKU : string.Empty,
                s.Quantity,
                s.ShippedQuantity,
                s.DeliveryQuantity,
                s.UnitPrice,
                s.Product != null ? s.Product.CostPrice : 0m,
                s.DiscountAmount,
                s.DiscountType,
                s.TotalDiscount,
                s.LineTotalPrice));
    }
}
