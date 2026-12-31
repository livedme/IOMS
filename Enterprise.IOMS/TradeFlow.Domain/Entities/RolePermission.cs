namespace TradeFlow.Domain.Entities
{
    /// <summary>
    /// Junction table linking roles and permissions (many-to-many relationship)
    /// </summary>
    public class RolePermission
    {
        /// <summary>
        /// Role identifier
        /// </summary>
        public string RoleId { get; set; } = string.Empty;

        /// <summary>
        /// Permission identifier
        /// </summary>
        public int PermissionId { get; set; }

        public Guid TenantId { get; set; }

        /// <summary>
        /// Navigation: The role
        /// </summary>
        public ApplicationRole? Role { get; set; }

        /// <summary>
        /// Navigation: The permission
        /// </summary>
        public Permission? Permission { get; set; }
    }
}