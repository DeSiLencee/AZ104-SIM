# Microsoft references for Part 6.1

Reviewed on 2026-12-22 for local implementation. The requested how-to-restore-user URL was unavailable. The current users-restore article below supplied the lifecycle rules. The documentation and image links are development references only.

| Microsoft source | Application and limits |
|---|---|
| [Microsoft Entra documentation](https://learn.microsoft.com/en-us/entra/) | Portal family and terminology. Index only. |
| [Microsoft Entra fundamentals documentation - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/) | Tenant concepts and directory basics. Index only. |
| [Microsoft Entra users, groups, licenses, and domains documentation - Microsoft Entra ID](https://learn.microsoft.com/en-us/entra/identity/users/) | User administration scope. Licensing and groups deferred. |
| [How to create, invite, and delete users in Microsoft Entra ID - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-create-delete-users) | Users → New user, member and guest wizard tabs and deletion. Local training substitutes for credentials. |
| [Microsoft Entra External ID documentation - Microsoft Entra External ID](https://learn.microsoft.com/en-us/entra/external-id/) | External collaboration scope. No provider or federation. |
| [Microsoft Entra RBAC documentation - Microsoft Entra ID](https://learn.microsoft.com/en-us/entra/identity/role-based-access-control/) | Directory roles are separate. No assignment. |
| [Azure RBAC documentation](https://learn.microsoft.com/en-us/azure/role-based-access-control/) | Resource roles apply at Azure scopes. No enforcement. |
| [Study guide for Exam AZ-104: Microsoft Azure Administrator](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104) | Practice user lifecycle and external users. No exam coverage claim. |
| [GitHub - MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator: AZ-104 Microsoft Azure Administrator · GitHub](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator) | Practice context. No lab automation or deployment. |
| [Default user permissions - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/users-default-permissions) | Account permission context. No access checks. |
| [How to manage user profile information in the Microsoft Entra admin center - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-manage-user-profile-info) | Overview → Edit properties, grouped fields and manager. Local forms omit unsupported properties. |
| [B2B guest user properties - Microsoft Entra External ID](https://learn.microsoft.com/en-us/entra/external-id/user-properties) | Guest identity and invitation state. Local status labels. |
| [Add B2B collaboration users - Microsoft Entra External ID](https://learn.microsoft.com/en-us/entra/external-id/add-users-administrator) | Simple guest address transformation and invitation. No external resolution. |
| [Self-service password reset policies - Microsoft Entra ID](https://learn.microsoft.com/en-us/entra/identity/authentication/concept-sspr-policy) | UPN character and length rules. No real password policy evaluation. |
| [user resource type - Microsoft Graph v1.0](https://learn.microsoft.com/en-us/graph/api/resources/user?view=graph-rest-1.0) | User identifiers, optional profile properties and usage location. Documentation only. |
| [Download a list of users in the Azure portal (Preview) - Microsoft Entra ID](https://learn.microsoft.com/en-us/entra/identity/users/users-bulk-download) | Download users workflow. Local CSV uses a fixed supported column set. |
| [How to manage groups - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-manage-groups) | Groups are a distinct workflow. Unavailable here. |
| [Restore or permanently remove recently deleted user - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/users-restore) | Deleted users, 30-day window, restore and permanent deletion. No automatic purge. |
| [Microsoft Entra admin center - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/entra-admin-center) | Home and Entra ID hierarchy. Search limited to users. |
| [Get subscription and tenant IDs in the Azure portal - Azure portal](https://learn.microsoft.com/en-us/azure/azure-portal/get-subscription-tenant-id) | Azure overview and tenant ID copy. Transition stays local. |
| [Reset a user's password - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/users-reset-password-azure-portal) | Administrator reset, externally managed credentials excluded. Training flags only. |
| [How to find your tenant ID - Microsoft Entra](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-find-tenant) | Tenant ID discovery. Fixed local tenant. |

## Visual references

| Microsoft screenshot | Source pixels | Application |
|---|---|---|
| [all-users-page.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-create-delete-users/all-users-page.png) | 1388 × 638 | Users and command placement, older Identity label |
| [create-new-user-basics-tab.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-create-delete-users/create-new-user-basics-tab.png) | 656 × 539 | Member Basics and tab order |
| [invite-external-user-basics-tab.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-create-delete-users/invite-external-user-basics-tab.png) | 598 × 576 | Guest Basics and stacked controls |
| [user-profile-overview.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-user-profile-info/user-profile-overview.png) | 878 × 561 | Overview, commands and secondary navigation |
| [user-profile-properties-tabbed-view.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-user-profile-info/user-profile-properties-tabbed-view.png) | 733 × 607 | Edit tabs |
| [user-profile-properties-single-page-view.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/how-to-manage-user-profile-info/user-profile-properties-single-page-view.png) | Supplementary | Profile layout variation |
| [entra-admin-center-home.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/entra-admin-center/entra-admin-center-home.png) | 1720 × 1010 | Header, navigation and shortcuts |
| [copy-tenant-id.png](https://learn.microsoft.com/en-us/azure/azure-portal/media/get-subscription-tenant-id/copy-tenant-id.png) | 526 × 227 | Azure Basic information |
| [entra-admin-identity.png](https://learn.microsoft.com/en-us/entra/fundamentals/media/entra-admin-center/entra-admin-identity.png) | 1389 × 789 | Entra ID navigation |

The list screenshot uses an earlier navigation generation. The newer Entra ID image guides the family menu. The local shell uses a 44 px header, 238 px primary rail, 184 px secondary rail and 13–14 px table and body text. Member Basics uses a 200 px label column and controls up to 390 px. Guest Basics stacks controls up to 420 px. These are local approximations. Assets are local and the Entra user icon is original.

## Part 6.1.1 follow-up • 2026-12-22

[Learn about the audit logs in Microsoft Entra ID](https://learn.microsoft.com/en-us/entra/identity/monitoring-health/concept-audit-logs) describes the activity, category, actor, target and changes. The local projection restricts details to IDs, type and field names. The [Microsoft audit tabs image](https://learn.microsoft.com/en-us/entra/identity/monitoring-health/media/concept-audit-logs/audit-log-tabs.png) is a reference for the directory context. No custom security features are included. The linked restore article was rechecked for the restoration window. Local validation safeguards are described in [the simulator guide](../../ENTRA.md).
