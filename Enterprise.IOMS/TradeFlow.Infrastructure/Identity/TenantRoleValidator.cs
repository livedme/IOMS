using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Infrastructure.Identity;

/// <summary>
/// Validates role names per tenant instead of globally, so different tenants can
/// define roles with the same name (e.g. TenantAdmin).
/// </summary>
public sealed class TenantRoleValidator : IRoleValidator<ApplicationRole>
{
    public async Task<IdentityResult> ValidateAsync(RoleManager<ApplicationRole> manager, ApplicationRole role)
    {
        var errors = new List<IdentityError>();

        if (string.IsNullOrWhiteSpace(role.Name))
        {
            errors.Add(manager.ErrorDescriber.InvalidRoleName(role.Name));
        }
        else if (role.Name.Contains('<') || role.Name.Contains('>'))
        {
            errors.Add(manager.ErrorDescriber.InvalidRoleName(role.Name));
        }

        if (!string.IsNullOrWhiteSpace(role.Name))
        {
            var normalizedName = manager.NormalizeKey(role.Name);
            var duplicateExists = await manager.Roles.AnyAsync(existing =>
                existing.Id != role.Id &&
                existing.TenantId == role.TenantId &&
                existing.NormalizedName == normalizedName);

            if (duplicateExists)
            {
                errors.Add(manager.ErrorDescriber.DuplicateRoleName(role.Name));
            }
        }

        return errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray());
    }
}
