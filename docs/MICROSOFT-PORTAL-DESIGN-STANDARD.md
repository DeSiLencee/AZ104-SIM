# Microsoft Administration Portal Fidelity Standard

Teach the learner the documented navigation, terminology and operation sequence of the correct Microsoft administration portal. Avoid generic SaaS styling, invented panels, premature controls, and rearranging verified fields. Technical correctness and educational fidelity take priority over development speed. The interface is English, carries AzureScope branding and is visibly an unofficial simulator.

| Family | Portal and documentation | Module boundary |
| --- | --- | --- |
| Azure | [Portal](https://portal.azure.com/) · [Microsoft Learn](https://learn.microsoft.com/en-us/azure/azure-portal/) | Azure resource management: subscriptions, resource groups, compute, networks, storage, monitoring, policy and backup |
| Microsoft Entra | [Admin center](https://entra.microsoft.com/) · [Microsoft Learn](https://learn.microsoft.com/en-us/entra/) | Future directory users, groups, applications, roles, Conditional Access and authentication methods |
| Microsoft 365 | [Admin center](https://admin.microsoft.com/) · [Microsoft Learn](https://learn.microsoft.com/en-us/microsoft-365/admin/) | Reserved for users, groups, licenses, domains and Microsoft 365 administration |
| Intune | [Admin center](https://intune.microsoft.com/) · [Microsoft Learn](https://learn.microsoft.com/en-us/intune/) | Reserved for device management, compliance, configuration and apps |
| Defender | [Portal](https://security.microsoft.com/) · [Microsoft Learn](https://learn.microsoft.com/en-us/defender-xdr/) | Reserved for incidents, alerts and endpoint security operations |

## Architecture and evidence

The current Razor shell identifies itself with `data-portal="azure"` and owns Azure navigation, styling and workflows. Future families should select separate Razor layouts and CSS token sets and keep their own navigation, lists, forms and commands. Reuse low-level controls and simulator services where their semantics match; do not inherit Azure chrome by default. Do not create placeholder shells for unimplemented families.

Follow the evidence and verification workflow in [AGENTS.md](../AGENTS.md). For each screen, record official source, screenshot if accessible, date, navigation path, page title, commands, form order, validation and interaction. Use **Verified against official reference**, **Partially verified**, **Unverified**, or **Requires correction**. Evidence for one feature (such as menu behavior) does not verify an entire screen. Record remaining differences rather than guessing authenticated portal details.

Use local Segoe UI when available; otherwise use system UI fonts. Do not distribute proprietary fonts or assets without appropriate terms. Microsoft's Azure architecture icon library is documented for diagrams and documentation; retain original semantic outline symbols for simulator UI unless suitable rights are verified. Keep local copies of AzureScope screenshots only.

Inspect actual screenshots in the official references before implementation. Measure useful proportions without assuming screenshot scale, record a discrepancy register, implement real interactive HTML, and inspect the rendered result across intended sizes. Use an owner-provided reference first when available; otherwise use accessible official screenshots and document what they do not establish. Fluent 2 supplements component choices, but it cannot verify a portal layout. A documented match in menu structure does not imply pixel parity.

## Visual acceptance gate
Actual portal layout is the visual specification. Microsoft-inspired styling alone is insufficient.
Require screen-specific references for every new resource page and verified field labels and ordering for every new creation wizard.
Use recognizable service-specific iconography where permitted. Avoid indiscriminate generic monochrome service icons.
Verify every implemented screen in a rendered browser, correct significant discrepancies before phase completion and document unverified details.
Preserve functional correctness throughout visual changes. Part 4 requires the project owner's explicit visual approval.
