using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Infrastructure.Data;

namespace TradeFlow.Infrastructure.Services
{
    /// <summary>
    /// Implementation of role service with tenant awareness
    /// </summary>
    public class RoleService : IRoleService
    {
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IDbContextFactory<ApplicationDbContext> _factory;

        public RoleService(
            IDbContextFactory<ApplicationDbContext> factory,
            RoleManager<ApplicationRole> roleManager)
        {
            _roleManager = roleManager;
            _factory = factory;
        }

        public async Task<IEnumerable<ApplicationRole>> GetTenantRolesAsync(Guid tenantId)
        {
            await using var db = await _factory.CreateDbContextAsync();
            return await db.Roles
                .AsNoTracking()
                .Where(r => r.TenantId == tenantId && r.IsActive)
                .OrderBy(r => r.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<ApplicationRole>> GetSystemRolesAsync()
        {
            await using var db = await _factory.CreateDbContextAsync();
            return await db.Roles
                .AsNoTracking()
                .Where(r => r.IsSystemRole && r.IsActive)
                .OrderBy(r => r.Name)
                .ToListAsync();
        }

        public async Task<ApplicationRole> CreateTenantRoleAsync(Guid tenantId, ApplicationRole role)
        {
            if (tenantId == Guid.Empty)
                throw new ArgumentException("Tenant is required.", nameof(tenantId));

            role.TenantId = tenantId;
            role.IsSystemRole = false;
            role.IsActive = true;
            role.CreatedAt = DateTime.UtcNow;
            role.UpdatedAt = DateTime.UtcNow;
            role.NormalizedName = _roleManager.NormalizeKey(role.Name);

            var result = await _roleManager.CreateAsync(role);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Failed to create role: {string.Join(", ", result.Errors.Select(e => e.Description))}");

            return role;
        }

        public async Task<IdentityResult> UpdateTenantRoleAsync(Guid tenantId, ApplicationRole role)
        {
            var existing = await _roleManager.Roles
                .FirstOrDefaultAsync(r => r.Id == role.Id && r.TenantId == tenantId && !r.IsSystemRole);

            if (existing is null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "RoleNotFound",
                    Description = "Role was not found for this tenant."
                });
            }

            existing.Name = role.Name?.Trim();
            existing.NormalizedName = _roleManager.NormalizeKey(existing.Name);
            existing.Description = role.Description?.Trim();
            existing.RoleLevel = role.RoleLevel;
            existing.IsActive = role.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;

            return await _roleManager.UpdateAsync(existing);
        }

        public async Task<IdentityResult> AddUserToTenantRoleAsync(ApplicationUser user, Guid tenantId, string roleName)
        {
            if (user.TenantId != tenantId)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "TenantMismatch",
                    Description = "User does not belong to this tenant."
                });
            }

            await using var db = await _factory.CreateDbContextAsync();
            var role = await ResolveRoleAsync(db, tenantId, roleName);

            if (role == null)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "RoleNotFound",
                    Description = $"Role '{roleName}' does not exist for this tenant."
                });
            }

            var existing = await db.UserRoles
                .AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == role.Id);

            if (existing)
                return IdentityResult.Success;

            db.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = role.Id
            });
            await db.SaveChangesAsync();

            return IdentityResult.Success;
        }

        public async Task<IdentityResult> RemoveUserFromTenantRoleAsync(ApplicationUser user, Guid tenantId, string roleName)
        {
            await using var db = await _factory.CreateDbContextAsync();
            var normalizedName = _roleManager.NormalizeKey(roleName);
            var roleIds = await db.Roles
                .Where(r => r.NormalizedName == normalizedName &&
                            (r.TenantId == tenantId || r.TenantId == Guid.Empty))
                .Select(r => r.Id)
                .ToListAsync();

            if (roleIds.Count == 0)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "RoleNotFound",
                    Description = $"Role '{roleName}' does not exist for this tenant."
                });
            }

            var memberships = await db.UserRoles
                .Where(ur => ur.UserId == user.Id && roleIds.Contains(ur.RoleId))
                .ToListAsync();

            if (memberships.Count == 0)
                return IdentityResult.Success;

            db.UserRoles.RemoveRange(memberships);
            await db.SaveChangesAsync();

            return IdentityResult.Success;
        }

        public async Task<bool> RoleExistsAsync(Guid tenantId, string roleName, string? excludeRoleId = null)
        {
            var normalizedName = _roleManager.NormalizeKey(roleName);
            await using var db = await _factory.CreateDbContextAsync();
            return await db.Roles.AnyAsync(r =>
                r.TenantId == tenantId &&
                r.NormalizedName == normalizedName &&
                (excludeRoleId == null || r.Id != excludeRoleId));
        }

        public async Task<ApplicationRole?> FindRoleByNameAsync(Guid tenantId, string roleName)
        {
            await using var db = await _factory.CreateDbContextAsync();
            return await ResolveRoleAsync(db, tenantId, roleName);
        }

        private async Task<ApplicationRole?> ResolveRoleAsync(ApplicationDbContext db, Guid tenantId, string roleName)
        {
            var normalizedName = _roleManager.NormalizeKey(roleName);
            var roles = await db.Roles
                .Where(r => r.NormalizedName == normalizedName &&
                            r.IsActive &&
                            (r.TenantId == tenantId || r.TenantId == Guid.Empty))
                .ToListAsync();

            return roles.FirstOrDefault(r => r.TenantId == tenantId) ?? roles.FirstOrDefault();
        }

        public async Task AssignPermissionsToRoleAsync(string roleId, Guid tenantId, IEnumerable<int> permissionIds)
        {
            await using var db = await _factory.CreateDbContextAsync();
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId && r.TenantId == tenantId);
            if (role == null)
                throw new InvalidOperationException("Role not found.");

            var ids = permissionIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var existingIds = await db.RolePermissions
                .Where(rp => rp.RoleId == roleId && rp.TenantId == tenantId)
                .Select(rp => rp.PermissionId)
                .ToListAsync();

            var validPermissionIds = await db.Permissions
                .Where(p => ids.Contains(p.Id) && !p.IsDeleted)
                .Select(p => p.Id)
                .ToListAsync();

            foreach (var permissionId in validPermissionIds.Except(existingIds))
            {
                db.RolePermissions.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId,
                    TenantId = tenantId
                });
            }

            role.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        public async Task RemovePermissionsFromRoleAsync(string roleId, Guid tenantId, IEnumerable<int> permissionIds)
        {
            await using var db = await _factory.CreateDbContextAsync();
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId && r.TenantId == tenantId);
            if (role == null)
                throw new InvalidOperationException("Role not found.");

            var ids = permissionIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var rolePermissions = await db.RolePermissions
                .Where(rp => rp.RoleId == roleId && rp.TenantId == tenantId && ids.Contains(rp.PermissionId))
                .ToListAsync();

            if (rolePermissions.Count == 0) return;

            db.RolePermissions.RemoveRange(rolePermissions);
            role.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        public async Task DeleteRoleAsync(string roleId, Guid tenantId)
        {
            await using var db = await _factory.CreateDbContextAsync();
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId && r.TenantId == tenantId);
            if (role == null) return;
            if (role.IsSystemRole)
                throw new InvalidOperationException("System roles cannot be deleted.");

            role.IsActive = false;
            role.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        public async Task<ApplicationRole?> GetRoleWithPermissionsAsync(string roleId, Guid tenantId)
        {
            await using var db = await _factory.CreateDbContextAsync();
            return await db.Roles
                .AsNoTracking()
                .Include(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(r => r.Id == roleId && r.TenantId == tenantId);
        }
    }
}