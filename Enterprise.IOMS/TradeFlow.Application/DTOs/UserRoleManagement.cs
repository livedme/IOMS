
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.DTOs
{
    public class UserRoleManagementDto
    {
    //    string Id, string FullName, string? Email, string? Department,
    //bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt, List<string> Roles,
    //Guid TenantId, string? TenantName, string? TenantCode

        public Guid CurrentTenantId { get; set; }
        public string CurrentTenantName { get; set; }
        public TenantStatus CurrentTenantStatus { get; set; }
        public List<BranchDto> Branches { get; set; } = new();      
        public List<UserItemDto> Users { get; set; } = new();
        public List<RoleItemDto> Roles { get; set; } = new();
        public List<PermissionItemDto> PermissionItems { get; set; } = new();

    }
}
