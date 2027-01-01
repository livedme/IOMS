using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TradeFlow.Application.DTOs;
using TradeFlow.Application.Interfaces;
using TradeFlow.Domain.Entities;
using TradeFlow.Infrastructure.Data;
using TradeFlow.Shared.Constants;

namespace TradeFlow.Infrastructure.Services
{
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ITenantProvider _tenantProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AuthenticationStateProvider _authenticationStateProvider;
        private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
        private readonly IRoleService _roleService;

        public UserManagementService(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ITenantProvider tenantProvider,
            IHttpContextAccessor httpContextAccessor,
            AuthenticationStateProvider authenticationStateProvider,
            IDbContextFactory<ApplicationDbContext> dbFactory,
            IRoleService roleService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _tenantProvider = tenantProvider;
            _httpContextAccessor = httpContextAccessor;
            _authenticationStateProvider = authenticationStateProvider;
            _dbFactory = dbFactory;
            _roleService = roleService;
        }

        public async Task<List<UserDto>> GetUsers(string? search)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var query = isPlatformAdmin
                ? _userManager.Users.AsQueryable()
                : _userManager.Users.Where(u => u.TenantId == tenantId).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(u => u.FullName.Contains(search) || u.Email!.Contains(search));

            var users = await query.OrderBy(u => u.FullName).ToListAsync();
            var tenants = await LoadTenantsAsync(users.Select(u => u.TenantId).Distinct().ToList());
            var result = new List<UserDto>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                tenants.TryGetValue(user.TenantId, out var tenant);
                result.Add(new UserDto(
                    user.Id, user.FullName, user.Email, user.Department, user.IsActive,
                    user.CreatedAt, user.LastLoginAt, roles.ToList(),
                    user.TenantId, tenant?.CompanyName, tenant?.CompanyCode));
            }
            return result;
        }

        public async Task<UserDto?> GetUserById(string userId)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var user = isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);
            if (user == null) return null;
            var roles = await _userManager.GetRolesAsync(user);
            var tenants = await LoadTenantsAsync([user.TenantId]);
            tenants.TryGetValue(user.TenantId, out var tenant);
            return new UserDto(
                user.Id, user.FullName, user.Email, user.Department, user.IsActive,
                user.CreatedAt, user.LastLoginAt, roles.ToList(),
                user.TenantId, tenant?.CompanyName, tenant?.CompanyCode);
        }

        private sealed record TenantLookup(string CompanyName, string CompanyCode);

        private async Task<Dictionary<Guid, TenantLookup?>> LoadTenantsAsync(List<Guid> tenantIds)
        {
            if (tenantIds.Count == 0)
            {
                return [];
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var tenants = await db.Tenants
                .AsNoTracking()
                .Where(t => tenantIds.Contains(t.Id) && !t.IsDeleted)
                .Select(t => new { t.Id, t.CompanyName, t.CompanyCode })
                .ToListAsync();

            return tenants.ToDictionary(t => t.Id, t => (TenantLookup?)new TenantLookup(t.CompanyName, t.CompanyCode));
        }

        public async Task<UserProfileDto?> GetCurrentUserProfile()
        {
            var principal = await GetPrincipalAsync();
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await GetUserProfileById(userId);
        }

        public async Task<UserProfileDto?> GetUserProfileById(string userId)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var user = isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId);
            if (user is null)
            {
                return null;
            }

            var roles = (await _userManager.GetRolesAsync(user)).ToList();

            await using var db = await _dbFactory.CreateDbContextAsync();
            var tenant = await db.Tenants
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == user.TenantId && !t.IsDeleted);

            return new UserProfileDto(
                user.Id,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                user.Department,
                user.IsActive,
                user.CreatedAt,
                user.LastLoginAt,
                roles,
                user.TenantId,
                tenant?.CompanyName,
                tenant?.CompanyCode,
                tenant?.LegalName,
                tenant?.TenantStatus.ToString());
        }

        public async Task ToggleUserActive(string userId)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var user = (isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId))
                ?? throw new KeyNotFoundException("User not found");
            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
        }

        public async Task<List<string>> GetRoles() => await _roleManager.Roles.Select(r => r.Name!).OrderBy(r => r).ToListAsync();

        public async Task<List<string>> GetUserRoles(string userId)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var user = (isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId))
                ?? throw new KeyNotFoundException("User not found");
            return (await _userManager.GetRolesAsync(user)).ToList();
        }

        public async Task AssignRole(string userId, string role)
        {
            var principal = await GetPrincipalAsync();
            var allowedRoles = GetAllowedRoles(principal);
            if (!allowedRoles.Contains(role, StringComparer.Ordinal))
            {
                throw new UnauthorizedAccessException($"You cannot assign the '{role}' role.");
            }

            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var tenantId = await _tenantProvider.GetTenantId();
            var user = (isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId))
                ?? throw new KeyNotFoundException("User not found");
            if (await _roleService.FindRoleByNameAsync(user.TenantId, role) is null)
                throw new InvalidOperationException($"Role '{role}' does not exist");
            var assignResult = await _roleService.AddUserToTenantRoleAsync(user, user.TenantId, role);
            if (!assignResult.Succeeded)
                throw new InvalidOperationException(string.Join(" ", assignResult.Errors.Select(error => error.Description)));
        }

        public async Task RemoveRole(string userId, string role)
        {
            var principal = await GetPrincipalAsync();
            var allowedRoles = GetAllowedRoles(principal);
            if (!allowedRoles.Contains(role, StringComparer.Ordinal))
            {
                throw new UnauthorizedAccessException($"You cannot remove the '{role}' role.");
            }
            var tenantId = await _tenantProvider.GetTenantId();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var user = (isPlatformAdmin
                ? await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId)
                : await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId))
                ?? throw new KeyNotFoundException("User not found");
            var removeResult = await _roleService.RemoveUserFromTenantRoleAsync(user, user.TenantId, role);
            if (!removeResult.Succeeded)
                throw new InvalidOperationException(string.Join(" ", removeResult.Errors.Select(error => error.Description)));
        }

        public async Task CreateRole(string roleName)
        {
            var principal = await GetPrincipalAsync();
            EnsurePlatformAdministrator(principal);

            if (await _roleService.RoleExistsAsync(Guid.Empty, roleName))
                throw new InvalidOperationException($"Role '{roleName}' already exists");

            var role = new ApplicationRole
            {
                Name = roleName,
                NormalizedName = _roleManager.NormalizeKey(roleName),
                TenantId = Guid.Empty,
                IsActive = true,
                IsSystemRole = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var createResult = await _roleManager.CreateAsync(role);
            if (!createResult.Succeeded)
                throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(error => error.Description)));
        }

        public async Task DeleteRole(string roleName)
        {
            var principal = await GetPrincipalAsync();
            EnsurePlatformAdministrator(principal);

            var role = await _roleService.FindRoleByNameAsync(Guid.Empty, roleName) ?? throw new KeyNotFoundException("Role not found");
            await _roleManager.DeleteAsync(role);
        }

        public async Task<List<string>> GetAllowedRoles()
        {
            var principal = await GetPrincipalAsync();
            return GetAllowedRoles(principal);
        }

        public async Task<List<TenantOptionDto>> GetTenants()
        {
            var principal = await GetPrincipalAsync();
            if (!Roles.IsPlatformAdmin(principal))
            {
                return [];
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            return await db.Tenants
                .AsNoTracking()
                .Where(tenant => !tenant.IsDeleted)
                .OrderBy(tenant => tenant.CompanyName)
                .Select(tenant => new TenantOptionDto(
                    tenant.Id,
                    tenant.CompanyName,
                    tenant.CompanyCode,
                    (int)tenant.TenantStatus))
                .ToListAsync();
        }

        public async Task<UserDto> CreateUser(CreateUserDto dto)
        {
            var principal = await GetPrincipalAsync();
            var isPlatformAdmin = Roles.IsPlatformAdmin(principal);
            var allowedRoles = GetAllowedRoles(principal);

            if (allowedRoles.Count == 0)
            {
                throw new UnauthorizedAccessException("You are not allowed to create users.");
            }

            if (!isPlatformAdmin && !allowedRoles.Contains(dto.Roles.FirstOrDefault(), StringComparer.Ordinal))
            {
                throw new UnauthorizedAccessException($"You cannot assign the '{dto.Roles.FirstOrDefault()}' role.");
            }

            Guid tenantId;
            if (isPlatformAdmin)
            {
                tenantId = dto.TenantId ?? throw new InvalidOperationException("Select a tenant for the new user.");

                await using var db = await _dbFactory.CreateDbContextAsync();
                var selectedTenant = await db.Tenants
                    .AsNoTracking()
                    .Where(tenant => tenant.Id == tenantId && !tenant.IsDeleted)
                    .Select(tenant => new { tenant.TenantStatus })
                    .FirstOrDefaultAsync();
                if (selectedTenant is null)
                {
                    throw new InvalidOperationException("The selected tenant no longer exists.");
                }

                var tenantRoles = (int)selectedTenant.TenantStatus == 0
                    ? Roles.PlatformRelatedRoles
                    : Roles.TenantRelatedRoles;
                if (!tenantRoles.Contains(dto.Roles.FirstOrDefault(), StringComparer.Ordinal))
                {
                    throw new UnauthorizedAccessException(
                        $"Role '{dto.Roles.FirstOrDefault()}' cannot be assigned to a user of this tenant.");
                }
            }
            else
            {
                tenantId = await _tenantProvider.GetTenantId();
            }

            var requestedRole = dto.Roles.FirstOrDefault();
            if (await _roleService.FindRoleByNameAsync(tenantId, requestedRole ?? string.Empty) is null)
            {
                throw new InvalidOperationException($"Role '{requestedRole}' does not exist.");
            }

            var email = dto.Email.Trim();
            if (await _userManager.FindByEmailAsync(email) is not null)
            {
                throw new InvalidOperationException("A user with this email already exists.");
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = dto.FullName.Trim(),
                Department = string.IsNullOrWhiteSpace(dto.Department) ? null : dto.Department.Trim(),
                TenantId = tenantId,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(error => error.Description)));
            }

            var roleResult = await _roleService.AddUserToTenantRoleAsync(user, tenantId, requestedRole!);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(error => error.Description)));
            }

            var tenants = await LoadTenantsAsync([user.TenantId]);
            tenants.TryGetValue(user.TenantId, out var tenant);
            return new UserDto(
                user.Id, user.FullName, user.Email, user.Department, user.IsActive,
                user.CreatedAt, user.LastLoginAt, dto.Roles ,
                user.TenantId, tenant?.CompanyName, tenant?.CompanyCode);
        }

        private async Task<ClaimsPrincipal> GetPrincipalAsync()
        {
            var httpUser = _httpContextAccessor.HttpContext?.User;
            if (httpUser?.Identity?.IsAuthenticated == true)
            {
                return httpUser;
            }

            var authenticationState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            return authenticationState.User;
        }

        private static List<string> GetAllowedRoles(ClaimsPrincipal principal)
        {
            if (Roles.IsPlatformAdmin(principal))
            {
                return [.. Roles.PlatformAdministrators, .. Roles.PlatformManagedRoles, .. Roles.TenantAdministrativeRoles];
            }

            if (Roles.IsTenantAdmin(principal))
            {
                return [.. Roles.TenantManagedRoles];
            }

            return [];
        }

        private static void EnsurePlatformAdministrator(ClaimsPrincipal principal)
        {
            if (!Roles.IsPlatformAdmin(principal))
            {
                throw new UnauthorizedAccessException("Only a System Admin or Super Admin can manage roles.");
            }
        }
    }
}
