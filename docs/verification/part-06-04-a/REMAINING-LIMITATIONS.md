# Remaining limitations

- Preview is read-capable across the current training inventory. List, details, search, history, exports, selectors and related links await authorization-aware visibility filtering. The batch visibility planner is available for that work.
- Full operation-specific enforcement, Entra directory role enforcement, deny assignments, ABAC, PIM, Microsoft authentication, real Azure connectivity and Azure Storage management are outside this phase.
- The planner separates verified requirements from unresolved deployment and cleanup behavior. Check the composite matrix before enabling any composite mutation. Preview supports the current local resources and one training tenant. Existing linked data-plane and cross-directory scenarios need additional models.
- The Training Operator is a local setup capability. Recovery remains accessible to the person controlling the simulator. The process intentionally forgets active sessions on restart. All-cookie removal creates a new browser context. Production token issuance and lifetimes are outside scope.
- Per-session serialization acts inside one process. No distributed cache or multi-host design. Reads may observe changes from an independent operator while evaluating, so a future mutation gate needs consistent revalidation.
- Picker and recovery controls are simulator-specific. Exact portal equivalence, all accessibility combinations and owner approval remain unverified.
