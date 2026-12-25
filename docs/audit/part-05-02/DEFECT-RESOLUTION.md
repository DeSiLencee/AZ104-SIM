# Defect resolution · 2026-12-21

## AS-01 · P1 · resolved in the supported graph

The earlier [stack trace](../part-05-01/exception.txt) shows EF severing a required tracked relationship before SaveChanges. Each link has an owning network and a restricted remote network. Sorting the networks cannot resolve a reciprocal pair.

Networks.DeleteGroup still verifies the confirmation, subscription, version multiset and cross-boundary dependencies. It stages NICs and disks, VMs, then sets and addresses. NetworkStore.RemoveGroupChildren stages all owned peerings and subnets before removing network principals. EF orders the SQL inside the existing single SaveChanges transaction. Group metadata and tags follow existing mappings. Activity events commit with deletion. History intentionally survives. No schema edits, FK bypass or broad cascade. Empty groups retain the ResourceGroups.Delete route.

A constraint-trigger test rejects the final group operation after child work. Reopening finds the original graph and no false success event. Existing write conflict handling returns a refresh/dependency message. Validation failures and SQL rollback are distinct. Rolled back transactions leave no committed success or failure event from that transaction.

[Microsoft group deletion](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/delete-resource-group) describes external dependencies that can prevent deletion. The local simulator conservatively blocks cross-group peerings and attached compute relationships crossing ownership boundaries. It does not attempt remote cleanup. This is a documented subset of provider behavior.

## AS-02 · P2 · resolved for supported host configuration

Program calls LocalBindings before initialization. It validates every effective URLs entry and named endpoint. Invalid input stops startup. The last Kestrel configuration loader receives an empty immutable endpoint source with reload disabled. Explicit Listen and ListenLocalhost calls use validated addresses. See [Kestrel configuration precedence](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0). No launch profile or appsettings endpoint was found. BindingTests exercise CLI URL and named configuration, including mixed safe/unsafe, wildcard, IPv6 any, userinfo and port-only inputs without opening a public socket. IPv6 acceptance was tested at construction, not with a live IPv6 client.

## Navigation investigations

The earlier planned VNet response has no confirmed cause. Current Web catalog status, Create forms and normal navigation passed. Compare the startup module identifier with the running assembly if it recurs. The first audit observed favorite and sidebar assertions before client state could be relied upon. Cold intercepted runs showed aborted local modules during rapid page replacement. Waiting for the document load boundary before inspecting favorites removes a synchronization gap. Passing runs cannot prove caching or timing caused the historical incidents. No forced sleeps or retry loops.
