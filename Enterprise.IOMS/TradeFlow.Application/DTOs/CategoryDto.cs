using System;
using System.Collections.Generic;
using System.Text;

namespace TradeFlow.Application.DTOs
{

    public record CategoryDtoModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public Guid? ParentCategoryId { get; set; }
    }

    // Categories
    public record CategoryDto(Guid Id, string Name, string? Description, Guid? ParentCategoryId, string? ParentCategoryName, int? ProductCount, string? Path, DateTime? CreatedAt);

    public record CreateCategoryDto(string Name, string? Description, Guid? ParentCategoryId);

}
