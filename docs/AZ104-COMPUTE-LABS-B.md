# Compute Exam Essentials B · PaaS and containers

**COMPUTE EXAM ESSENTIALS B IMPLEMENTED — AWAITING OWNER VERIFICATION**

The accepted Compute A HF3 fixture is `/Users/silence/AzureScope-ComputeA-HF3-TGXT0M`. The owner verified 474/474 in both configurations. The 3B paths below have source evidence only. The owner must still check discovery, builds, persistence, upgrade, navigation and rendering. Use Training Operator in a disposable synthetic environment. All actions manipulate local metadata. Never enter credentials, secrets, actual connection strings, real hostnames or personal data.

## Scope and navigation

Use **All services** or **Create a resource**. Search for Container registries, Container instances, Container Apps, App Service plans or App Services. Choose Create, select a subscription and resource group, enter a name and choose an offline region. Use Review + create and Create. Open the result in Overview. For these labs keep dependencies in one enabled subscription and one region, for example eastus. Use distinct resource names. Reopen each result from All resources and its resource group. Inspect Activity log after an accepted change and a rejected one. Search by name and revisit from Recent resources. Check a service favorite, then remove it.

The five catalog entries use shared search, service favorites, resource lists, subscription filters, groups, versioned commands, deployments, recent views, tags and event history. Creation and administration require Training Operator because the simulator lacks complete authorization for cross-resource writes and image data. Registry access evaluates a separate synthetic identity on a single registry. Existing IAM scope and access controls continue to govern the surrounding portal. An exercise assignment has no effect on directory membership or IAM role grants. Compare the classic registry roles with Azure management-plane access. Real provider authorization, ABAC, individual workload principals and role propagation are outside this profile.

## Lab 1 · Manage a registry and its images

**Objective** · Separate resource administration, read access and push access.

1. Create **Container registries** → labregistry, Basic. Compare Standard and Premium on the pricing selector. Try a hyphenated registry name first, then correct it. Record the displayed login server.
2. Open Repositories. Try Simulate push on sample:v1 with the admin disabled and the practice identity unassigned. Expect denial. In Access keys assign AcrPush to the practice identity, save and push sample:v1 and sample:v2.
3. Change to AcrPull. Pull v1, then try pushing v3. Explain the difference. Enable Admin user, remove the v2 tag, verify v1 survives, push v2 again and disable admin. Keep AcrPull for labs 2–3.
4. After removing all dependent workloads, enable admin and delete the sample repository. Verify both tags disappear. Remove the role and turn admin off.

**Expected** · Registry access and tags persist. A registry write permission does not by itself authorize a practice image push. Untag affects one entry. Repository deletion removes its tags.

**Troubleshooting** · A successful template or registry operation can coexist with an image pull failure. Check the registry, repository, exact tag, identity role and admin setting in that order. A linked workload protects required image metadata.

**Guided command reading** · Read these strings only. Match `az acr login --name labregistry` to authentication, `docker tag sample:v1 labregistry.azurecr.io/sample:v1` to local naming, `docker push labregistry.azurecr.io/sample:v1` to publication and `docker pull labregistry.azurecr.io/sample:v1` to retrieval. Predict the two results for AcrPull and check them with the portal buttons. No CLI, Docker, registry connection, binary image, real credential or digest store is involved. One tag represents one synthetic manifest. AzureScope limits the public source to sample tags. Registry selection uses the same subscription and region to simplify dependency checks. This is a local exercise constraint.

## Lab 2 · Deploy and administer Container Instances

**Objective** · Choose a group for a short-lived workload and distinguish resource sizing from scaling replicas.

1. Create **Container instances** → labgroup. Select labregistry, sample:v1, 1 CPU and 2 GiB. Use Public, a unique DNS label such as labgroupdemo, TCP 80, Always and MODE Demo. Review the simulated name and state.
2. Stop, start and restart the group. Under Containers redeploy with 2 cores and 4 GiB. Check the saved sizing after navigation. Compare Never for a one-off job and OnFailure for retrying a failed job.
3. Create a second group with the public sample, Private networking, no DNS label, a dedicated practice subnet, port 8080 and Never. Compare both overviews. Delete the private group after checking the subnet dependency.

**Expected** · Start changes Stopped to Running. Restart validates access again. A larger group keeps one group identity. Only the public profile accepts a DNS label.

**Troubleshooting** · Clear the public DNS label for a private group. Avoid subnets with NICs or existing integrations. Recreate a group to change its placement or restart policy. If restart fails after access revocation, repair the pull grant.

**Limits** · CPU and memory pairs use a small teaching profile. Running describes simulated lifecycle state. No process, egress NAT, real DNS reservation, streaming logs or actual restart occurs.

## Lab 3 · Manage Container Apps revisions and scaling

**Objective** · Compare a revision rollout with group redeployment and calculate replica demand.

1. Create **Container Apps** → labapi. Enter practice as the environment, choose labregistry, sample:v1, 1 CPU, 2 GiB, a practice secret reference and external ingress targeting 80. The reference identifies a built-in fictional value. Switch to internal ingress on port 8080, save, then return to external.
2. Under Containers create a new revision using the same registry, sample:v2, 2 cores, 4 GiB and MODE Test. In Revisions and replicas enable multiple revisions and give the latest 20%. Verify the prior revision receives 80%. Return to single mode with 100% after comparison.
3. In Scale choose min 0, max 3, HTTP concurrency 10 and synthetic demand 24. Evaluate, then repeat with 0 and 75. Compare with raising CPU on the group in lab 2.

**Expected** · The three requested evaluations yield 3, 0 and 3 replicas. Internal ingress restricts visibility to the practice environment. A revision captures a template change, while a traffic change updates the weights.

**Troubleshooting** · A split needs a second revision, multiple mode and valid percentages. Fix the memory-to-core pair before retrying a revision. A lower bound above the upper bound is rejected.

**Limits** · The named environment is a local placement label. The latest pair shares traffic. Keep both revisions on the same registry. Evaluation uses rounded-up synthetic demand divided by the target, bounded by the chosen limits. No KEDA, HTTP traffic, secrets, background scaling or live replica measurements.

## Lab 4 · Share and scale an App Service plan

**Objective** · Match OS and region, scale the tier and control shared instance capacity.

1. Create **App Service plans** → labplan, Linux, Basic, one instance. From Apps, create **App Services** → labweb, Code, Linux and a listed runtime. Use the existing labplan. Create a second app on that plan with Container and sample:v1. To rehearse the alternate path, leave the existing selector empty and fill Create new on a separate Web App review.
2. Check the plan's Apps list and both plan links. Stop and restart one site. Verify the sibling remains running. Try Add slot on Basic.
3. Choose Scale up and select Standard. Use Scale out to set two instances manually. Enable custom autoscale with minimum 1, maximum 3 and synthetic CPU 80. Run a second evaluation at 20. Reopen both apps and compare the plan and capacity.
4. Deploy sample:v2 to production from Deployment Center. Check deployment history. Attempt plan deletion with apps attached.

**Expected** · The slot check fails on Basic. Standard enables slots. The high CPU sample produces three instances and the low sample drops the count to two. All sites on the plan share capacity. A tier change preserves releases and settings.

**Troubleshooting** · An incompatible region or OS blocks creation. Remove dependent features and reduce capacity before selecting a smaller plan. Autoscale uses Standard or PremiumV3 in this exercise.

**Limits** · The Free, Basic, Standard and PremiumV3 choices are representative. Bounds apply to this local profile. The CPU rule performs one explicit evaluation using synthetic input. No charging, scheduling engine, builds or source connections.

## Lab 5 · Stage and swap an application

**Objective** · Separate swappable release settings from slot-specific configuration.

1. Use labweb on the Standard plan. Save production MODE Live, Main LiveDb and the sticky environment Production. Create staging from Deployment slots. Read the two rows before editing.
2. In Environment variables choose Staging, MODE Test, Main TestDb and sticky environment Staging. Deploy sample:v3 to Staging. Reopen Deployment slots and preview the swap.
3. Predict which settings will follow the release. Swap. Inspect both rows and swap back to rehearse rollback.

**Expected** · Production receives sample:v3, Test and TestDb while its sticky setting stays Production. Staging receives the prior production deployment and retains its own environment. A second swap reverses the exchange.

**Troubleshooting** · Confirm the running state, selected slot and plan. Preview alone leaves both rows in place. Review both sticky values before completing a swap.

**Limits** · One staging slot, one practice release per slot and three predefined values. Metadata moves synchronously. Warmup, live routing, deployment pipelines and database content are outside the exercise.

## Lab 6 · Verify a hostname, secure traffic and restore a backup

**Objective** · Prove ownership, bind a certificate, separate inbound and outbound controls and restore production configuration.

1. Use labweb on Standard. Prepare a Standard StorageV2 account with the Storage lab and a dedicated regional VNet subnet. Open Custom domains, enter www.example.test and read the CNAME and TXT values. In DNS zones create a public example.test zone on this subscription. Add CNAME www targeting the displayed app hostname and TXT asuid.www with the displayed synthetic verification code.
2. Validate and add the name. Open Certificates and bind the simulated SNI certificate. In Configuration enforce HTTPS Only and choose minimum TLS 1.2. Explain why redirecting HTTP and validating a TLS hostname serve different purposes.
3. In Networking allow only the documentation subnet 192.0.2.0/24 inbound and configure regional integration outbound. Predict the decisions for 192.0.2.10 and 198.51.100.10. Verify that subnet deletion is blocked, then detach integration.
4. **Guided private endpoint** · Sketch a client using the ordinary app hostname, a CNAME to the private-link hostname, an A record in privatelink.azurewebsites.net and a linked client VNet. Compare your Storage private endpoint and identify the direction of each path. Expected answer: inbound private addressing needs an endpoint and resolvable private DNS. App integration provides outbound reachability. The existing endpoint engine supports Storage targets.
5. In Backups select your storage account, save the daily schedule and capture a manual backup. Change production MODE and deployment label. Restore the selected point and compare the release, sticky setting, domain and network configuration. Clear practice backups before deleting the destination.

**Expected** · Both DNS records must match for a new mapping. Binding needs a verified name. In the access example only the first client is admitted. Restore recovers the production release and app configuration. Domain and access settings remain independent.

**Troubleshooting** · Check the subscription and record labels. Use asuid.www for TXT because a CNAME cannot share its record name. Resolve incompatible SKUs, busy subnets and missing backup targets. Create a backup before selecting a restore point.

**Limits** · DNS checks query the simulator's public records at verification time. The certificate and schedule are settings. There is no live certificate authority, web endpoint, inbound packet processing, backup timer, file payload, database restoration, SAS or external storage. The custom backup profile uses a same-region Standard general-purpose v2 account and assumes service reachability.

## Reference and acceptance record

The service family is Azure Portal. Use [registry creation](https://learn.microsoft.com/en-us/azure/container-registry/container-registry-get-started-portal), [repository permissions](https://learn.microsoft.com/en-us/azure/container-registry/container-registry-roles), [ACI creation](https://learn.microsoft.com/en-us/azure/container-instances/container-instances-quickstart-portal), [ACI redeployment](https://learn.microsoft.com/en-us/azure/container-instances/container-instances-update), [Container Apps creation](https://learn.microsoft.com/en-us/azure/container-apps/quickstart-portal) and [HTTP scaling](https://learn.microsoft.com/en-us/azure/container-apps/scale-app).

For Web Apps see [plan features](https://learn.microsoft.com/en-us/azure/app-service/overview-hosting-plans), [scale up](https://learn.microsoft.com/en-us/azure/app-service/manage-scale-up), [slots](https://learn.microsoft.com/en-us/azure/app-service/deploy-staging-slots), [custom domains](https://learn.microsoft.com/en-us/azure/app-service/app-service-web-tutorial-custom-domain), [TLS](https://learn.microsoft.com/en-us/azure/app-service/configure-ssl-bindings), [VNet integration](https://learn.microsoft.com/en-us/azure/app-service/overview-vnet-integration) and [backup](https://learn.microsoft.com/en-us/azure/app-service/manage-backup).

**Partially verified** for navigation, hierarchy, labels and workflow against Learn text. Project details precede resource details on Basics. ACR uses name, region and SKU. ACI separates image/resources, networking and advanced fields. Container Apps separates environment, container and ingress. Web Apps use publish, runtime, OS, plan and deployment controls. The shared wizard keeps region next to the resource name and reuses tags and review. Operator guidance, deterministic evaluation buttons, release labels and role choices are simulator controls.

**Unverified** for layout dimensions, icons, typography, spacing, density, exact field order, menu grouping, individual dialogs, error display and interactions. Learn exposed image links for [ACR options](https://learn.microsoft.com/en-us/azure/container-registry/media/container-registry-get-started-portal/configure-container-registry-options.png), [ACI Basics](https://learn.microsoft.com/en-us/azure/container-instances/media/container-instances-quickstart-portal/qs-portal-03.png), [ACI Networking](https://learn.microsoft.com/en-us/azure/container-instances/media/container-instances-quickstart-portal/qs-portal-04.png) and [slot source and target](https://learn.microsoft.com/en-us/azure/app-service/media/web-sites-staged-publishing/swap-configure-source-target-slots.png). The web responses supplied links without inspectable pixels. Dimensions were unavailable. Use redacted screen-specific references where necessary. No local screenshots or comparisons were produced. For each list, creation step, overview, action and error path record viewport, blade width, label order, command placement, commit or rollback, reload outcome and a local capture. Assign Verified against official reference, Partially verified, Unverified or Requires correction independently. Owner visual approval remains a separate gate.

## Static handoff

Use a clean synthetic copy. The owner verified Compute A HF3 with five restored projects, no errors or warnings, 13/13 historical and 474/474 full in Debug and Release with zero skips. 3B adds five navigation theory rows, four Compute facts and one denied-preview fact. **484 expected per configuration** subject to compilation and discovery. The 13-case filter stays separate. The historical fixture and downgrade guards are unchanged.

Migration 20 adds nullable hosting configuration and reference columns to ComputeResources plus a filtered local uniqueness index. The original family constraint stays in place. ParentId links apps to plans. Restrictive references protect the selected registry, subnet and backup account. The SQLite profile limits one resource name across the hosting and availability-set family in a group. The converted JSON contains release labels, role choices, simulated backup metadata, traffic splits and practice values. Removing a hosting resource releases its references. Clear backup history before switching destinations. Deletion of a shared plan requires removal of every hosted application first.

The static review checked the service catalog and symbols, availability and route assertions, Training Operator checks in both command layers, resource versions, creation review, EF mappings, tags and activity flow, binary-free configuration, subnet and parent dependencies, configuration inputs, Razor action names and test imports. No build, test discovery, migration, application, browser or learner-database access occurred. Owner verification must exercise every command and normal portal entry point. Expected case totals describe source additions only.

## Owner verification commands

Use only a fresh isolated checkout and disposable synthetic data. Keep the accepted HF3 source and databases separate. Run from the solution directory and stop on failure.


```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~Hosting|FullyQualifiedName~ComputeEssentials|FullyQualifiedName~ComputeTests|FullyQualifiedName~PortalTests|FullyQualifiedName~ManagementTests|FullyQualifiedName~EnforcementTests"
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Release --no-build -m:1
```

Expect 13/13 from the historical selection and 484/484 full per configuration if all new cases are discovered and pass. Record every failure, warning, skipped case and exit code. Confirm the upgraded history ends in ComputeEssentials then Hosting. Seed an isolated synthetic HF3 migration-19 database with the accepted code and open only the disposable copy through ordinary initialization after the automated checks. Verify pre-existing VM, storage, network, activity, role and resource IDs, then create all five types and reopen. Recheck retained plan ownership, images, revisions, slot swap and restore history. Preserve the original fixture and every downgrade prohibition.

## Affected files


- `src/AzureScope.Core` · `Compute.cs`, `Hosting.cs`
- `src/AzureScope.Infrastructure` · `ComputeStore.cs`
- `src/AzureScope.Infrastructure/Migrations` · `20270104000100_Hosting.cs`
- `src/AzureScope.Simulation` · `ComputeCatalog.cs`, `ComputeEssentials.cs`, `ComputeService.cs`, `HostingInput.cs`, `HostingService.cs`, `HostingSites.cs`, `Networks.cs`
- `src/AzureScope.Web/Identity` · `ResourceCommands.cs`
- `src/AzureScope.Web/Pages` · `Compute.cshtml.cs`, `CreateCompute.cshtml`, `CreateCompute.cshtml.cs`, `CreateResource.cshtml`
- `src/AzureScope.Web/Pages/Shared` · `_Compute.cshtml`, `_Hosting.cshtml`, `_HostingBasics.cshtml`, `_HostingImage.cshtml`, `_HostingSite.cshtml`, `_HostingSteps.cshtml`, `_HostingSubnet.cshtml`
- `src/AzureScope.Web/Portal` · `ComputeViews.cs`, `ServiceCatalog.cs`
- `src/AzureScope.Web/wwwroot/icons` · `portal.svg`
- `tests/AzureScope.Tests` · ComputeTests.cs, EnforcementTests.cs, ManagementTests.cs and PortalTests.cs. The additions stay in existing Xunit fixtures. Identity preview uses its established host and antiforgery helper. The migration chain assertion retains all prior identifiers.

See the [coverage matrix](AZ104-COVERAGE-MATRIX.md) for the row-by-row mapping and totals.
