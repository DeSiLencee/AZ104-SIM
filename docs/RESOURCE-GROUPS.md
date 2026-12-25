# Resource groups

Open **Resource groups → Create**. The wizard uses **Basics → Tags → Review + create**. Select an enabled local subscription and training region. Server validation runs at review and again at creation, even if the browser skips review.

Names are 1–90 UTF-16 code units with Unicode letters or decimal digits and `_ - . ( )`. A final period is not permitted. Display casing is retained; names compare case-insensitively per subscription using the simulator's invariant Unicode key. The same name may exist in another subscription. No renaming or region changes are exposed.

Use the detail blade to inspect the ARM ID, Location, Subscription, Tags and empty Resources list. **Tags → Apply** saves up to 50 pairs. Names may have 1–512 characters, cannot include control characters or `< > % & \\ ? /`, and compare case-insensitively. Values may be empty and may have up to 256 characters; case and whitespace are preserved. Tags do not inherit. The list's text filter also matches `Name=Value` tag text (a local simplification of Azure's filter UI).

**Delete resource group** requires the exact displayed name in a confirmation form. In Azure this operation targets the group and its contents. Here, only empty groups can be deleted; unexpected registered children block deletion. Deletion removes recent references, but not management history.
