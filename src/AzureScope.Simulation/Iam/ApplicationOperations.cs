namespace AzureScope.Simulation.Iam;

// Primary operations only. These are not sufficient to authorize a composite workflow.
public static class ApplicationOperations
{
    const string Vm="Microsoft.Compute/virtualMachines/", Network="Microsoft.Network/";
    public static string? Primary(string page,string command)=>(page,command) switch
    {
        ("ResourceGroupsList","List")=>"Microsoft.Resources/subscriptions/resourceGroups/read",
        ("CreateGroup","Create")=>"Microsoft.Resources/subscriptions/resourceGroups/write",
        ("GroupDetail","Delete")=>"Microsoft.Resources/subscriptions/resourceGroups/delete",
        ("Compute","View VM")=>Vm+"read",
        ("Compute","Start")=>Vm+"start/action",
        ("Compute","Restart")=>Vm+"restart/action",
        ("Compute","Stop")=>Vm+"deallocate/action",
        ("Compute","Shutdown")=>Vm+"powerOff/action",
        ("Compute","Delete VM")=>Vm+"delete",
        ("Compute","Resize" or "AttachDisk" or "DetachDisk" or "AttachNic" or "DetachNic")=>Vm+"write",
        ("CreateCompute","storage-accounts")=>"Microsoft.Storage/storageAccounts/write",
        ("CreateCompute","virtual-machines")=>Vm+"write",
        ("Compute","Expand") or ("CreateCompute","disks")=>"Microsoft.Compute/disks/write",
        ("CreateCompute","availability-sets")=>"Microsoft.Compute/availabilitySets/write",
        ("CreateCompute","network-interfaces") or ("Compute","Security" or "Ip" or "Associate" or "Disassociate")=>Network+"networkInterfaces/write",
        ("CreateCompute","public-ip-addresses")=>Network+"publicIPAddresses/write",
        ("CreateNetwork","virtual-networks") or ("Network","Spaces")=>Network+"virtualNetworks/write",
        ("CreateNetwork","network-security-groups")=>Network+"networkSecurityGroups/write",
        ("Network","Subnet" or "Associate" or "Dissociate")=>Network+"virtualNetworks/subnets/write",
        ("Network","DeleteSubnet")=>Network+"virtualNetworks/subnets/delete",
        ("Network","Rule")=>Network+"networkSecurityGroups/securityRules/write",
        ("Network","DeleteRule")=>Network+"networkSecurityGroups/securityRules/delete",
        ("Network","Peer")=>Network+"virtualNetworks/virtualNetworkPeerings/write",
        ("Network","DeletePeer")=>Network+"virtualNetworks/virtualNetworkPeerings/delete",
        ("Iam","assign")=>IamService.Write,
        ("Iam","remove")=>IamService.Delete,
        ("CustomRoles","save")=>IamService.DefinitionWrite,
        ("CustomRoles","delete")=>IamService.DefinitionDelete,
        _=>null
    };
}
