namespace ClaimsLab.Models;

public class Tenant
{
    public int Id {get;set;}
    public string Name {get; set;} = string.Empty;
}

public class TenantMembership
{
    public int TenantId {get;set;}
    public string UserId {get;set;} = string.Empty;
}

public class TenantAsset
{
    public int Id {get;set;}
    public int TenantId {get;set;}
    public string Name {get;set;} = string.Empty;
    public string Type {get;set;} = string.Empty;
    public string Status {get;set;} = string.Empty;
}

public record CreateAssetRequest(
    string? Name,
    string? Type
);