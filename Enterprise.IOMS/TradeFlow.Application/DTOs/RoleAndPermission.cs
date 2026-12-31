
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.DTOs
{
    public sealed class UserItemDto
    {
        public Guid Id { get; set; } = Guid.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
        public string RolesDisplay => Roles.Count == 0 ? "No role" : string.Join(", ", Roles);
        public int? BranchId { get; set; }
        public string BranchName { get; set; } = "-";
        public Guid TenantId { get; set; }
        public string TenantName { get; set; } = "-";
        public string TenantCode { get; set; } = "-";
        public bool EmailConfirmed { get; set; }
        public RoleLevel RoleLevel { get; set; }
        public bool IsActive { get; set; }
        public string Department { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }

    //    string Id, string FullName, string? Email, string? Department,
    //bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt, List<string> Roles,
    //Guid TenantId, string? TenantName, string? TenantCode

    }

    public sealed class RoleItemDto
    {
        public string Id { get; set; } = string.Empty;
        public Guid TenantId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? TenantName { get; set; } = string.Empty;
        public string? TenantCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int UsersCount { get; set; }
        public RoleLevel RoleLevel { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystemRole { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string NormalizedName { get; set; }
        public string ConcurrencyStamp { get; set; }
    }

    public sealed class PermissionItemDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Resource { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public int PermissionOrder { get; set; }
        public FeatureGroup FeatureGroup { get; set; }
        public bool IsAssigned { get; set; }
    }
}
