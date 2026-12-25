namespace AzureScope.Simulation.Management;

public sealed record AzureRegion(string Id, string Name, string Geography)
{
    public const string Reference = "https://learn.microsoft.com/en-us/azure/reliability/regions-list";
    public bool Supported => true;
}

public static class RegionCatalog
{
    public static IReadOnlyList<AzureRegion> All { get; } = [
        new("eastus", "East US", "United States"), new("eastus2", "East US 2", "United States"),
        new("westus2", "West US 2", "United States"), new("westus3", "West US 3", "United States"),
        new("centralus", "Central US", "United States"), new("northeurope", "North Europe", "Europe"),
        new("westeurope", "West Europe", "Europe"), new("uksouth", "UK South", "United Kingdom"),
        new("germanywestcentral", "Germany West Central", "Germany"), new("francecentral", "France Central", "France"),
        new("switzerlandnorth", "Switzerland North", "Switzerland"), new("canadacentral", "Canada Central", "Canada"),
        new("southeastasia", "Southeast Asia", "Asia Pacific"), new("australiaeast", "Australia East", "Australia"),
        new("japaneast", "Japan East", "Japan"), new("centralindia", "Central India", "India")
    ];

    public static string Display(string id) => All.FirstOrDefault(region => region.Id == id)?.Name ?? id;
}
