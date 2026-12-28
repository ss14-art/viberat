A robust file update generally follows:

1. serialize and validate the complete new content;
2. create a unique temporary file in the destination filesystem;
3. write all bytes;
4. flush buffers when durability is required;
5. close the temporary file;
6. atomically replace or rename into place;
7. for crash durability, sync the parent directory where supported or use the platform equivalent.

Back up the previous version before replacement if recovery requires it. Clean up any remaining temporary file on failure. If metadata sync fails after replacement, report that the new file may already be visible but durability is unconfirmed.

Do not reuse a predictable shared temp name for concurrent writers.
