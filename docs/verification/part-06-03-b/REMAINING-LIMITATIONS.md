# Boundaries

- Only the current training directory, subscriptions, resource groups and supported standalone resources participate. No management group, child-resource or arbitrary extension hierarchy. No service principals, managed identities or Microsoft 365 group entitlement.
- Fourteen built-in roles and 43 operations form a local subset. Check access lists role assignments. Diagnostics calculate supported atomic operations and cannot predict success of a complete deployment or external request.
- No custom role creation, Azure deny assignment management, Azure ABAC condition evaluation, PIM, eligible activation, schedules, simulated user switching, actual authorization enforcement, real Azure authentication, Microsoft Graph or real Azure connectivity.
- View my access awaits an explicit simulated user in Part 6.4. Disabled users can retain grants. No account can initiate real cloud activity here.
- Updates are read immediately on a fresh request. No simulation of token lifetimes, propagation delays, concurrent snapshot isolation or indirect data access. A caller must declare any known unsupported restriction. The local model cannot detect restrictions outside its data.
- Owner approval, exact spacing, typography, native symbols and all theme or content permutations remain unverified. Screenshot review covered the smallest desktop size and representative dark list. Wider sizes received width checks. Scope and group filters are local selects and the portal-only deny list is omitted.
