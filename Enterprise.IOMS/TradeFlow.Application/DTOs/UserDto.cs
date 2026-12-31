using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.DTOs;

public record UserDto(string Id, string FullName, string? Email, string? Department,
    bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt, List<string> Roles,
    Guid TenantId, string? TenantName, string? TenantCode);
public class UserModelDto
{
    public Guid? UserId { get; set; } = Guid.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string? Department { get; set; }
    public List<string> Roles { get; set; } = new();
    public int? BranchId { get; set; }
    public string BranchName { get; set; } = "-";
    public Guid? TenantId { get; set; }
    public string TenantName { get; set; } = "-";
    public bool EmailConfirmed { get; set; }
    public RoleLevel RoleLevel { get; set; }
    public bool IsActive { get; set; }
}
public record CreateUserDto(
    Guid? UserId,
    string FullName,
    string Email,
    string Password,
    string? Department,
    List<string> Roles,
    Guid? TenantId);

public record UserProfileDto(
    string Id,
    string FullName,
    string? Email,
    string? PhoneNumber,
    string? Department,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    List<string> Roles,
    Guid TenantId,
    string? TenantName,
    string? TenantCode,
    string? TenantLegalName,
    string? TenantStatus);

public record TenantOptionDto(Guid Id, string CompanyName, string CompanyCode, int TenantStatus);

public record FilterItem(Guid Id, string Name, bool IsSelect);
