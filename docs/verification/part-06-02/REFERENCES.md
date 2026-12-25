# Microsoft references • 2026-12-22

These public development references were accessible. No live tenant was used.

| Source | Use and scope |
|---|---|
| [Manage groups](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-manage-groups) | Entra ID → Groups, creation, owners and security nesting. The article describes a portal name check. Display names are not database keys here. |
| [Dynamic membership rules](https://learn.microsoft.com/en-us/entra/identity/users/groups-dynamic-membership) | User properties, string comparisons, Boolean and null literals, logical precedence. Supported subset below. |
| [Validate rules](https://learn.microsoft.com/en-us/entra/identity/users/groups-dynamic-rule-validation) | Rule testing with selected users. The simulator returns local match results. |
| [Restore a deleted group](https://learn.microsoft.com/en-us/entra/identity/users/groups-restore-deleted) | 30 days for both supported types. Cloud security recovery is a public-cloud preview with exclusions including EDU OBD and classic audience targeting. |
| [Users and groups](https://learn.microsoft.com/en-us/entra/identity/users/) | Scope and navigation index. No licensed service is provisioned. |
| [Create and monitor dynamic groups](https://learn.microsoft.com/en-us/entra/identity/users/groups-create-rule) | Configure Rules, status and pause. Local processing is synchronous. |
| [Azure RBAC](https://learn.microsoft.com/en-us/azure/role-based-access-control/) | Resource authorization remains a separate future concern. |
| [AZ-104 study guide](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104) | Identity and governance learning scope. |
| [MicrosoftLearning AZ-104](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator) | Exercise context only. No external deployment. |
| [Group properties](https://learn.microsoft.com/en-us/graph/api/resources/group?view=graph-rest-1.0) | Microsoft 365 alias uniqueness, 64-character maximum, On and Paused. Documentation only. The local alias alphabet is narrower. |
| [Recover from deletions](https://learn.microsoft.com/en-us/entra/architecture/recover-from-deletions) | Object IDs and membership retention for supported users and groups. Owner edge retention here is a simulation choice. |

## Official screenshots inspected before implementation

- [All groups](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-groups/new-group.png)
- [New group and member selection](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-groups/add-members.png)
- [Overview and secondary navigation](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-groups/groups-members-owners.png)
- [Members and commands](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-groups/groups-remove-member.png)
- [Group memberships](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-groups/nested-groups-selected.png)
- [Configure Rules](https://learn.microsoft.com/en-us/entra/identity/users/media/groups-create-rule/update-dynamic-group-rule.png)
- [Validate Rules](https://learn.microsoft.com/en-us/entra/identity/users/media/groups-dynamic-rule-validation/validate-tab-results.png)
- [Deleted groups](https://learn.microsoft.com/en-us/entra/identity/users/media/groups-restore-deleted/deleted-groups3.png)

The list and deleted examples use a dark top bar, primary and secondary menus, horizontal command bar, search and dense table. The current Entra ID label takes precedence over older Identity captures. The group form uses a narrow stacked column and a right-side selection pane. Member views distinguish direct and expanded membership. The original rule editor separates configuration and validation, placing rule text below expressions. The local layout reuses a 44 px header, 238 px family navigation and 184 px secondary navigation. No Microsoft screenshots ship as runtime assets.

[Microsoft Entra service limits](https://learn.microsoft.com/en-us/entra/identity/users/directory-service-limits-restrictions) documents the maximum of 100 user owners per group. The local owner picker supports directory users only. Deleted users retain their owner slots until removal or permanent purge.
