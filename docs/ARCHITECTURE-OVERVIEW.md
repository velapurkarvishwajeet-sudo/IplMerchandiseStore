# Architecture and design patterns

The backend follows Clean Architecture: the Domain contains business rules, the Application layer coordinates use cases, Infrastructure implements persistence and background recovery, and the API exposes HTTP contracts. Dependencies point inward so business behavior is not tied to Cosmos DB or ASP.NET Core.

Application use cases use CQRS-style commands and queries, with handlers kept alongside their request types. Repositories isolate persistence, while domain entities enforce rules such as cart item uniqueness and limited-edition quantity limits.

Cart writes use Cosmos ETags for optimistic concurrency. Idempotency records protect retried cart mutations and checkout requests. Checkout spans separate persistence partitions, so it uses inventory reservations, compensation, and a recovery worker rather than assuming a cross-partition transaction. A renewable customer-scoped lease coordinates checkout and recovery; cart mutations rely on conditional ETag writes.
