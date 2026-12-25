# Resource discovery and visibility

PortalInventory builds a request-scoped map from ResourceVisibilityPlanner. The planner loads local subscription, group, compute and network scopes, directory membership, definitions and relevant assignments in batches. Each candidate retains its effective access for additional command hints. The planner applies the registered provider read action at that candidate’s ARM ancestry. Separate resource-level or group-level grants can reveal a descendant without revealing its siblings.

The portal treats collection discovery as a local index over individually readable resources. This allows a learner with a single VM grant to navigate through All resources, global search or its direct link. A visible resource’s ARM ID includes the group name and subscription ID. When subscription read is absent the portal can use the GUID as context. Creation selectors use readable groups and can show their containing subscription GUID.

Portal lists, favorites, recent items, resource blades, create selectors and search JSON use the visible collection before presentation, pagination or export. Related assets are looked up independently. VM runtime status requires instanceView/read. A visible VNet or NSG can expose its own embedded subnet, rule and link configuration. Knowing a peer ID does not reveal the peer’s independent properties. Group deletion confirmation retains existing concurrency checks and does not list unreadable children. Dashboard currently has no resource tiles.

Subscription-scoped Activity Log reads select permitted subscriptions before the per-subscription event limit. A permitted historical event may describe a deleted resource. Deployment history requires group-scoped deployment and operation reads and readable operation targets. The local deployment record is simulator history. Simulated traffic diagnostics evaluate filtered resources, with readable endpoint runtime information for VM traffic.

Visible collections live for one request. Simulated GETs render inside a SQLite read snapshot. Back/forward cache restoration reloads the document. Notifications use the existing protected TempData cookie with the active session generation. Selecting an identity clears pending messages. An open tab can retain the HTML it already received until navigation. Its old forms cannot execute under another generation.

[Surface inventory](verification/part-06-04-b/VISIBILITY-MATRIX.md) · [Scope reference](https://learn.microsoft.com/en-us/azure/role-based-access-control/scope-overview)
