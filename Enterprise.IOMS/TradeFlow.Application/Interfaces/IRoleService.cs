using Microsoft.AspNetCore.Identity;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Interfaces;

/// <summary>
/// Service interface for managing roles with tenant awareness
/// </summary>
public interface IRoleService
{
    Task<IEnumerable<ApplicationRole>> GetTenantRolesAsync(Guid tenantId);
    Task<IEnumerable<ApplicationRole>> GetSystemRolesAsync();
    Task<ApplicationRole> CreateTenantRoleAsync(Guid tenantId, ApplicationRole role);
    Task<IdentityResult> UpdateTenantRoleAsync(Guid tenantId, ApplicationRole role);
    Task<IdentityResult> AddUserToTenantRoleAsync(ApplicationUser user, Guid tenantId, string roleName);
    Task<IdentityResult> RemoveUserFromTenantRoleAsync(ApplicationUser user, Guid tenantId, string roleName);
    Task<bool> RoleExistsAsync(Guid tenantId, string roleName, string? excludeRoleId = null);
    Task<ApplicationRole?> FindRoleByNameAsync(Guid tenantId, string roleName);
    Task AssignPermissionsToRoleAsync(string roleId, Guid tenantId, IEnumerable<int> permissionIds);
    Task RemovePermissionsFromRoleAsync(string roleId, Guid tenantId, IEnumerable<int> permissionIds);
    Task DeleteRoleAsync(string roleId, Guid tenantId);
    Task<ApplicationRole?> GetRoleWithPermissionsAsync(string roleId, Guid tenantId);
}
