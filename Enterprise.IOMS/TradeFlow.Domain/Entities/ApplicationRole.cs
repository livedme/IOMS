using Microsoft.AspNetCore.Identity;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities
{

    /// <summary>
    /// Extended role for FleetFlow with tenant awareness and additional metadata
    /// </summary>
    public class ApplicationRole : IdentityRole
    {
        /// <summary>
        /// The tenant (company) this role belongs to
        /// </summary>
        public Guid TenantId { get; set; }

        /// <summary>
        /// Role description
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Whether this is a system-wide role (available to all tenants)
        /// </summary>
        public bool IsSystemRole { get; set; } = false;

        public RoleLevel RoleLevel { get; set; } = RoleLevel.Staff;

        /// <summary>
        /// Whether this role is active
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// When this role was created
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When this role was last updated
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Navigation: Permissions assigned to this role
        /// </summary>
        public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
   
}