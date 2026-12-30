using AzureScope.Core.Compute;

namespace AzureScope.Simulation.Compute;

public sealed class HostingInput
{
    public string? NewPlan { get; set; }
    public Guid? Plan { get; set; }
    public Guid? Registry { get; set; }
    public Guid? Network { get; set; }
    public Guid? Destination { get; set; }
    public string Tier { get; set; } = "Basic";
    public string Os { get; set; } = "Linux";
    public string Access { get; set; } = "Public";
    public string Image { get; set; } = "sample:v1";
    public int Cpu { get; set; } = 1;
    public int Memory { get; set; } = 2;
    public string? Environment { get; set; }
    public string? Label { get; set; }
    public string Restart { get; set; } = "Always";
    public int Port { get; set; } = 80;
    public string Ingress { get; set; } = "External";
    public bool Multiple { get; set; }
    public int Traffic { get; set; } = 100;
    public int Minimum { get; set; } = 1;
    public int Maximum { get; set; } = 3;
    public int Threshold { get; set; } = 10;
    public int Demand { get; set; }
    public bool Automatic { get; set; }
    public int Capacity { get; set; } = 1;
    public string Publish { get; set; } = "Code";
    public string Runtime { get; set; } = ".NET 10";
    public string Setting { get; set; } = "Demo";
    public string Connection { get; set; } = "DemoDb";
    public string Sticky { get; set; } = "Production";
    public bool Slot { get; set; }
    public string? Domain { get; set; }
    public string Tls { get; set; } = "1.2";
    public bool Https { get; set; }
    public bool Admin { get; set; }
    public string Restriction { get; set; } = "Allow all";
    public bool Daily { get; set; }
    public int Index { get; set; }

    public static HostingInput From(Hosting resource)
    {
        var state = resource.Configuration;
        return new()
        {
            Plan = resource.ParentId, Registry = resource.RegistryId, Network = resource.HostingSubnet, Destination = resource.DestinationId,
            Tier = state.Tier, Os = state.Os, Access = state.Access, Image = state.Image,
            Cpu = state.Cpu, Memory = state.Memory, Environment = state.Environment, Label = state.Label,
            Restart = state.Restart, Port = state.Port, Ingress = state.Ingress, Multiple = state.Multiple,
            Traffic = state.Traffic, Minimum = state.Minimum, Maximum = state.Maximum, Threshold = state.Threshold,
            Automatic = state.Automatic, Capacity = state.Capacity, Publish = state.Publish, Runtime = state.Runtime,
            Setting = state.Production.Setting, Connection = state.Production.Connection, Sticky = state.ProductionSticky,
            Domain = state.Domain, Tls = state.Tls, Https = state.Https, Admin = state.Admin, Restriction = state.Restriction, Daily = state.Daily
        };
    }
}
