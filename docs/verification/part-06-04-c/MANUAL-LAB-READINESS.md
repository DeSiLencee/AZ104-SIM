# Isolated manual lab

Use the .NET 10 SDK, Node.js for the isolated copy, a local browser, a free loopback port and restored packages in the local NuGet cache. From the repository root in macOS zsh, reproduce the browser runner's solution boundary and launch command. The gate exercised the equivalent Node copy, build and DLL invocation. This shell transcription is for the owner.

```sh
lab=$(mktemp -d /private/tmp/AzureScopeLab.XXXXXX) || exit 1
cp AzureScope.sln "$lab/" || exit 1
node -e 'const fs = require("node:fs"), path = require("node:path")
fs.cpSync("src", path.join(process.argv[1], "src"), {
  recursive: true,
  filter: file => !["bin", "obj", "data"].includes(path.basename(file))
})' "$lab" || exit 1
cd "$lab" || exit 1
dotnet build src/AzureScope.Web || exit 1
cd src/AzureScope.Web || exit 1
pwd -P
dotnet bin/Debug/net10.0/AzureScope.Web.dll --urls http://127.0.0.1:56214
```

Confirm the printed directory ends in the new AzureScopeLab folder's src/AzureScope.Web. From another shell use the printed absolute directory and run `ls -l ../../data/azurescope.db` there. DatabasePathResolver walks up to the first AzureScope.sln. A different port alone uses the same database. Open http://127.0.0.1:56214 in a fresh profile. Keep a separate operator profile. Stop with Ctrl+C. To return, open a new terminal in the original solution root, run `dotnet run --project src/AzureScope.Web` and use http://localhost:5100 in your normal profile. Never copy the lab database back.

## Build manually as Training Operator

1. Subscriptions → AzureScope Lab Subscription. Resource groups → Create in East US for RG-Production, RG-Development and RG-Network.
2. Virtual networks → Create. In production create VNET-PROD (10.0.0.0/16) with SNET-WEB (10.0.1.0/24). In development create VNET-DEV (10.1.0.0/16) with SNET-TEST (10.1.1.0/24). Network security groups → Create NSG-PROD-WEB and NSG-DEV-TEST. Place both in RG-Network for one administration scope. As operator use Subnets → Associate with the respective subnet.
3. Virtual machines → Create. Create VM-PROD-01 and VM-DEV-01 in their respective groups using the matching network and subnet. Use only fictional simulation inputs. Prepare dependencies as operator because restricted delegated deployment branches can stop at a simulator limitation.
4. Microsoft Entra ID → Open Microsoft Entra admin center → Users → New user. Create Sercan Ozer, Alex Morgan, Linda Davis, Daniel Miller and Emma Taylor. Under Groups → All groups create two security groups, put Alex in the inner group and that group in the outer group.
5. At each scope use Access control (IAM) → Add → Add role assignment → Review + assign. Give Sercan Owner and Daniel Reader at subscription, Linda Network Contributor on RG-Network, Emma no grants. Linda can edit the NSGs. A linked operation may need a separate grant on the target network. In RG-Production add a custom VM Helpdesk role with Microsoft.Compute/virtualMachines/ read, instanceView/read, start/action and restart/action (append each verb to the prefix). Assign it to the outer group.
6. Account menu → Switch simulated identity. Check All resources, VM → Access control (IAM) → View my access, VM power state, NSG rules and Activity log. Try helpdesk start on a deallocated VM, verify Reader restrictions and remove the inner membership from the operator profile. Refresh before checking revocation. Use Return to Training Operator for recovery, including after restart. Azure Owner still needs operator recovery for directory changes.

The automated fixture uses equivalent roles with different names. The owner creates the proposed topology. See [existing exercises](../../labs/part-06-04-b-authorization-enforcement.md) and [limitations](REMAINING-LIMITATIONS.md).
