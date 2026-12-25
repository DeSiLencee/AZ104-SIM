# Activity log and deployments

Use **Activity log** from a subscription, group, or the Resource groups list. Filter simulated events by time range, subscription, group, operation and status. Expand a row to see the caller, category, resource ID, event and correlation IDs, and details. The view returns the newest 200 matching events.

`Microsoft.Resources/subscriptions/resourceGroups/write`, `Microsoft.Resources/subscriptions/resourceGroups/delete` and `Microsoft.Resources/tags/write` identify supported local operations. The simulation records successful commits and relevant rejected submitted requests with valid resource scope. Wizard review, an incorrectly typed deletion confirmation, ordinary validation and page views are not management operations. Activity survives group deletion. No Azure Monitor ingestion or alerts are implemented.

Local notifications describe actual completed actions. Dismissal affects only the notification UI. Direct resource group writes do not create deployment rows. Network and compute creation history is visible under Deployments.
