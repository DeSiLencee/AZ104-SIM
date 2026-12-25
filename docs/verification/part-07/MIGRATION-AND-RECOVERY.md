# Persistence

ReadAccess already exists in account JSON. No schema upgrade required for these edits. The bounded reader returns bytes in memory. No durable content or download route exists.

After approval use a consistent offline backup of a closed database in a disposable checkout only. Check foreign keys and integrity before and after startup. Compare account IDs, settings, subnet associations, grants and activity. On failure stop the disposable instance and recreate the test copy from backup. Keep the original untouched.
