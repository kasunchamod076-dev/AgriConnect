namespace AgriConnect.Contracts.Enums;

// Canonical role names enforced across JWT claims and [Authorize(Roles = ...)] policies.
public static class RoleNames
{
    public const string Farmer = "Farmer";
    public const string Supplier = "Supplier";
    public const string Officer = "AgricultureOfficer";
    public const string Admin = "Administrator";
}
