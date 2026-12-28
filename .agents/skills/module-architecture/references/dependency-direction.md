Shared must not depend on Server or Client.

Server may depend on Shared. Client may depend on Shared. Server and Client must not depend on each other.

Base projects must not acquire references to a feature module. A module may extend base content through public APIs, events, prototypes, or narrow base changes.

Do not add module-to-module references for convenience. Before adding a project reference, explain why an event, interface, shared contract, or owner-local implementation is insufficient.
