# ARM resource identifiers

Resource groups expose `/subscriptions/{subscriptionId}/resourceGroups/{name}` with the original name intact. The parser recognizes tenant root, subscription scope, group scope, provider-qualified resources, nested type/name pairs and appended provider-qualified extension sections. It exposes the subscription, group and parent scope where present; equality ignores case without rewriting display paths. It validates path structure, not every Azure provider's naming grammar. Management groups are not administered, and AzureScope does not assume every resource is group-scoped.

Razor routing uses simulator GUIDs for group pages, never treats an ARM ID as a URL to request, and never calls an Azure endpoint.
