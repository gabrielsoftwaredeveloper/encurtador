# Data Model: Encurtador de Links

## Entity: ShortLink

Represents one immutable short-code-to-destination association and its accumulated successful redirects.

| Field | Type | Required | Rules |
|---|---|---:|---|
| `Id` | Guid | Yes | Primary key generated when the link is created. |
| `Code` | string (max 20) | Yes | Display form of the short code. Generated codes use uppercase; custom codes preserve the creator's casing. |
| `NormalizedCode` | string (max 20) | Yes | Uppercase canonical form used for lookup and uniqueness. A unique database index is required. |
| `DestinationUrl` | string (max 2048) | Yes | Absolute URL with `http` or `https` scheme. Immutable after creation. |
| `ExpiresAtUtc` | UTC `DateTime`, nullable | No | Null means no expiry. Otherwise the link is expired when current UTC time is equal to or later than this value. |
| `AccessCount` | 64-bit integer | Yes | Starts at zero; increases by one only for an active link access that will redirect. Never decreases. |

### Code invariants

- The allowed alphabet is `23456789ABCDEFGHJKMNPQRSTUVWXYZ`; validation accepts lowercase equivalents and canonicalizes for comparison.
- Generated codes contain exactly 7 characters.
- Custom codes contain 4–20 characters inclusive.
- Uniqueness is defined over `NormalizedCode`, so two codes differing only by letter case conflict.
- The database enforces uniqueness with an index. The application service also checks availability for useful feedback, but treats the index as authoritative during concurrent creation.

### Lifecycle and access accounting

1. **Created**: code, destination, optional future expiration, and a zero access count are persisted.
2. **Active**: no expiration exists, or current UTC time is earlier than the expiration.
3. **Expired**: current UTC time is equal to or later than expiration. Redirect attempts do not change the count; the accumulated count remains queryable.

For redirect, the service obtains the immutable destination and asks the repository to increment only if the matching row is still active. The repository performs a single atomic database update equivalent to `AccessCount = AccessCount + 1`, including the active-expiration predicate. One affected row permits the redirect; zero rows means the link expired before the increment and the request must not redirect. The application never reads a count and writes a computed replacement.

### Persistence constraints

- `NormalizedCode` has a unique index.
- `AccessCount` is non-null and initialized to zero. The only application write operation for this field is the atomic increment; no edit endpoint or decrement operation exists.
- `DestinationUrl` is immutable after creation.
- Store expiration values in UTC `DateTime`, not `DateTimeOffset`, because SQLite cannot translate ordering/comparison operations on `DateTimeOffset` to SQL.
- There is no separate per-access entity: only the aggregate count is in scope. Geographic, device, and per-visitor records are excluded.
- No management-key field is modeled. The count is public to anyone who knows the code, so a management secret and its hash are not part of this design.
