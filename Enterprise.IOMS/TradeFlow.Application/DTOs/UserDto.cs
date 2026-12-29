namespace TradeFlow.Application.DTOs;

public record UserDto(string Id, string FullName, string? Email, string? Department,
    bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt, List<string> Roles,
    Guid TenantId, string? TenantName, string? TenantCode);

public record CreateUserDto(
    string FullName,
    string Email,
    string Password,
    string? Department,
    string Role,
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
