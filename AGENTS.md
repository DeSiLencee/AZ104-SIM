# AzureScope permanent development rules

## Azure Portal fidelity
- Reproduce the real Microsoft Azure Portal as closely as possible, preserving navigation patterns, menu locations, page and field names, buttons, tabs, resource blades, workflows, Azure-like colors, typography, spacing, icons and layouts.
- Do not add unnecessary custom dashboards, decorative cards, charts, gradients, visual elements, invented screens or configuration options. The interface is entirely in English.
- Document unverified UI differences and use verified reference screenshots and official Microsoft documentation for future modules.

## Microsoft Administration Portal Fidelity Standard

- Use the equivalent Microsoft administration portal for each module. Do not invent dashboards, navigation, configuration screens, field names or workflow steps when a reference exists. Keep the UI entirely in English.
- Preserve verified information hierarchy, menu names/order/grouping, command placement, form and blade layouts, field order, wizard steps, validation, confirmations and interaction patterns. Do not rearrange verified fields for aesthetic reasons or replace verified workflows with simplified ones.
- Avoid generic SaaS styling, decorative illustrations, oversized headings, unnecessary rounded cards, gradients and other decoration absent from the reference. Prioritize technical correctness and educational fidelity over development speed.
- Preserve distinct AzureScope branding and the unofficial simulator notice. Reproduce navigation and functional patterns with a visually distinguishable interface. Use only assets and fonts permitted for this use; do not copy unlicensed portal assets.
- Choose Azure Portal for Azure resource management, Entra Admin Center for directory administration, and the Microsoft 365, Intune or Defender portal for their corresponding future modules. Do not force these families into a single shell or implement empty portal placeholders.
- For every module, inspect actual screenshots embedded in official Microsoft references before implementing UI; document dimensions or proportions when measurable, reproduce verified navigation and functional layout in HTML, and inspect local screenshots before declaring verification. When the owner supplies a screenshot, prioritize it for that screen. If a specific reference cannot be accessed, continue with available official references and disclose what remains unverified. Microsoft-inspired color and typography alone are not verification.

Required workflow for every future service module:

1. Identify the correct Microsoft administration portal.
2. Identify official documentation.
3. Obtain available verified reference screenshots.
4. Document the actual navigation path.
5. Document the actual page layout.
6. Document actual configuration fields.
7. Document actual field ordering.
8. Document actual validation rules.
9. Implement the interface.
10. Implement the simulated behavior.
11. Execute automated tests.
12. Capture local screenshots.
13. Compare the implementation against references.
14. Correct significant discrepancies.
15. Document remaining differences and limitations.

Use the statuses **Verified against official reference**, **Partially verified**, **Unverified**, and **Requires correction**. Assess layout, navigation, hierarchy, typography, spacing, density, labels, icons, workflow and interactions. Do not report similarity percentages or unsupported pixel parity. Do not request credentials or bypass authentication; when documentary evidence is insufficient, request redacted reference screenshots.

## Technical accuracy
- Simulate Azure resource relationships and configuration behavior accurately within the supported scope; never invent Azure-specific rules.
- Use official Microsoft documentation as the primary source of truth. Distinguish documented, simulated and unsupported behavior.
- Do not silently claim unsupported features, full Azure compatibility, or Microsoft endorsement. Validate Azure-specific behavior with automated tests and prefer correctness over feature quantity.

## AZ-104 learning requirements
- Prioritize the current official AZ-104 study guide. Support future free-practice, guided-lab, automatic validation, enterprise scenarios, simulated resource create/modify/delete, persisted state and environment reset.

## Safety and cost
- Never provision real Azure resources, integrate subscriptions, request credentials, keys or payment information, make outbound cloud-management API calls, or execute real Azure CLI commands. CLI features must be explicitly simulated.
- Run locally without cloud costs, bind to localhost by default, do not expose publicly, and identify AzureScope as an unofficial educational simulator.

## Engineering rules
- Target .NET 10, ASP.NET Core Razor Pages, C#, EF Core 10, SQLite, HTML/CSS/JavaScript, xUnit and Git. Support macOS and Windows without Docker, VMs, Kubernetes, external databases or cloud services.
- Keep dependencies clean: Core depends on nothing; Infrastructure and Simulation depend on Core; Web may depend on Core, Infrastructure and Simulation.
- Do not implement future phases prematurely. Do not overwrite unrelated files. Do not create remote repositories or push externally.

## Visual acceptance gate
Actual portal layout is the visual specification. Microsoft-inspired styling alone is insufficient.
Require screen-specific references for every new resource page and verified field labels and ordering for every new creation wizard.
Use recognizable service-specific iconography where permitted. Avoid indiscriminate generic monochrome service icons.
Verify every implemented screen in a rendered browser, correct significant discrepancies before phase completion and document unverified details.
Preserve functional correctness throughout visual changes. Part 4 requires the project owner's explicit visual approval.

## Functional completion gate
For Azure Portal, Microsoft Entra Admin Center, Microsoft 365 Admin Center, Intune and Defender, source files, database tables, a direct HTTP 200, passing unit tests or a menu entry alone never establish completion. Require functional implementation, correct service registration, normal portal navigation, successful learner interaction, server-side validation, persisted results, dependency validation, automated regression coverage, browser verification and accurate documentation of unsupported behavior. Exercise every future service from normal portal entry points. Direct URLs are supplementary only.
