# AzureScope Part 5.2 · 2026-12-21

AS-01 and AS-02 are resolved for the supported scope. No confirmed P0/P1 remains. All seven browser workflows passed. Both configurations passed 136 tests each. Review of the changes can begin. Phase acceptance remains open for additional evidence. No Part 6 work.

Status | Original | Current
---|---:|---:
COMPLETE |268|333
PARTIAL |86|39
BROKEN |2|0
UNVERIFIED |16|0
MISSING |0|0
NOT CONNECTED |0|0
OUT OF SCOPE |0|0
In scope |372|372
Verified |72.0%|89.5%

The 65 newly credited criteria comprise two broken group deletion requirements, 16 previously unverified rows and 47 partials. Of the original 86 partials, three involved loopback enforcement, none represented a confirmed absent in-scope function, 68 needed verification, 12 reflect documented simulation limits and three are deferred tabs. Of the 68, 44 gained evidence and 24 remain partial. No requirement was dropped. The percentage is neither portal similarity nor exam coverage.

New functional evidence includes shell controls, address space removal, subnet edit/delete, network and disk activity, cross-region and self-peering cases, protocol selection, VM Properties and NIC/public IP dissociation. Additional tests cover graph rollback, local startup, disk/LUN limits, NIC and public IP protection, availability domains, zone restrictions and four-layer cross-subnet traffic. The historical VNet placeholder cause remains unknown. Current routes passed.

## Review links
- [All 372 rows, changes, limitations and tests](UPDATED-TRACEABILITY.md)
- [Causes and corrections](DEFECT-RESOLUTION.md)
- [Reproduction and results](REGRESSION-RESULTS.md)
- [Remaining limitations and Microsoft screenshot comparisons](REMAINING-LIMITATIONS.md)

## Files
- Core/Network.cs, Simulation/Networks.cs and Infrastructure/NetworkStore.cs under src/AzureScope.* implement dependency sequencing.
- Web/Program.cs and LocalBindings.cs enforce startup and record the module ID. Pages/CreateCompute.cshtml and its page model, Pages/Shared/_Network.cshtml, wwwroot/js/compute.js, network.js and wwwroot/css/site.css implement the scoped UI adjustments.
- tests/AzureScope.Tests/{ComputeTests,FoundationTests,NetworkTests}.cs and tests/browser/{compute,networking,portal-smoke,service-navigation,guardrails,mixed,run-regression,shell-controls}.mjs provide regression coverage.
- AGENTS.md, README.md, docs/ACTIVITY-LOG.md, COMPUTE.md, NETWORKING.md and this audit directory document the changes. Part 5.1 evidence is unchanged.

Start from the solution root with `dotnet run --project src/AzureScope.Web` and open http://localhost:5100. Git remained main without commits and with pre-existing untracked project directories. No commits or pushes.

PART 5.2 INCOMPLETE — ADDITIONAL REMEDIATION REQUIRED
