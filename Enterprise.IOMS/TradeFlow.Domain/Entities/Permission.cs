using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities
{
    public class Permission : BaseEntityWithoutTenant
    {
        /// <summary>
        /// Unique permission code (e.g., "TRUCK_CREATE", "TRIP_VIEW")
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Human-readable permission name
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Detailed description of what this permission allows
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Resource category (e.g., "Truck", "Trip", "Driver", "Invoice")
        /// </summary>
        public string Resource { get; set; } = string.Empty;

        /// <summary>
        /// Action type (e.g., "Create", "Read", "Update", "Delete", "Export")
        /// </summary>
        public string Action { get; set; } = string.Empty;
        /// <summary>
        /// Order of the permission
        /// </summary>
        public FeatureGroup? FeatureGroup { get; set; }
        
        public int PermissionOrder { get; set; }       
        
        /// <summary>
        /// Navigation: Roles that have this permission
        /// </summary>
        public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
}