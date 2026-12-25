# Training region catalog

The [region definitions](../src/AzureScope.Simulation/Management/RegionCatalog.cs) are a 16-region public-cloud subset checked against the [Microsoft Learn region list](https://learn.microsoft.com/en-us/azure/reliability/regions-list) (2026-12-17). The list includes East US, East US 2, West US 2, West US 3, Central US, North Europe, West Europe, UK South, Germany West Central, France Central, Switzerland North, Canada Central, Southeast Asia, Australia East, Japan East and Central India. The persisted values are canonical location identifiers such as `westeurope`, not display labels.

Regional options in the group wizard are for metadata residency; they are not statements about whether any other service is available or where its resources must reside. Future resource modules must verify their own regional rules.
