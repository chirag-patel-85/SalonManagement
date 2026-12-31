using System.ComponentModel.DataAnnotations;

namespace SalonManagement.Application;

public sealed record LoginRequest(
    [property: Required, EmailAddress, MaxLength(256)] string Email,
    [property: Required, MaxLength(128)] string Password);
public sealed record SelectBranchRequest(Guid BranchId);
public sealed record BranchDto(Guid Id, string Code, string Name, string Address, string TimeZoneId, string CurrencyCode);
public sealed record UserDto(string Id, string DisplayName, string Email, IReadOnlyList<string> Roles);
public sealed record SessionDto(UserDto User, BranchDto? SelectedBranch, DateTime ExpiresAtUtc);
public sealed record WorkspaceDto(BranchDto Branch, string Status, string Message);

public static class Roles
{
    public const string Owner = "Owner";
    public const string Receptionist = "Receptionist";
    public const string ServiceProvider = "ServiceProvider";
}
