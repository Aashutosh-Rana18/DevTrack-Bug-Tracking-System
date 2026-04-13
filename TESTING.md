# DevTrack verification

Plan written before repairs at deb3896. Each numbered row describes one scenario with multiple assertions. T01–T23 are xUnit tests. T24–T26 are separate checks.

ID | Feature | Type | Preconditions | Steps | Input | Expected result | Actual result | Pass/Fail
---|---|---|---|---|---|---|---|---
T01|JWT and BCrypt provider|Unit|Local issuer|Hash, verify and issue twice|Unicode password, wrong password|Salted hashes, distinct jti, subject, email, role, session and expiry|Pending first run|BLOCKED
T02|Workflow rules|Unit|Status policy|Check transition matrix|All statuses and unassigned|Only open to in progress to resolved to closed, plus reopen|Pending first run|BLOCKED
T03|Exception middleware|Unit|Throwing delegate|Invoke middleware|Private diagnostics, timeout|Redacted 500 and 503|Pending first run|BLOCKED
T04|Startup configuration|Failure|Empty config directory|Launch with missing or bad settings|Absent SQL, short signing key, zero lifetime, invalid bootstrap|Stop before serving, no secrets|Pending first run|BLOCKED
T05|Migrations and seed|SQL|Fresh SQL database|Start twice, check history, roles, admin and constraints|Duplicate email and missing project|One migration, three roles, one admin, FK and uniqueness enforced|Pending first run|BLOCKED
T06|Signup, login, logout|API|New account|Register, login, query me, logout, replay both tokens|Mixed case email, Unicode name, injected role field|Developer only, no hash returned, invalidated sessions|Pending first run|BLOCKED
T07|Invalid credentials|API|Registered email|Repeat registration and try invalid bodies|Duplicate, absent, wrong password, empty, null, long UTF-8, wrong type|409, 401 and 400|Pending first run|BLOCKED
T08|Bearer authorization|API|Swagger paths|Try each protected operation, malformed and expired token|Anonymous, one second expired|401 throughout|Pending first run|BLOCKED
T09|Manage roles|API|Admin and Developer|List, change role, reuse token, login again|Tester, invalid role, self, missing user, nonadmin|Persisted role, revoked token, invalid operations denied|Pending first run|BLOCKED
T10|Project CRUD|SQL/API|Admin and member|Create, list, follow Location, edit, delete, reread|Unicode, duplicate, long, blank, missing, nonadmin|Shared catalog, admin changes only, validated data|Pending first run|BLOCKED
T11|Bug lifecycle|Journey|Admin, Tester, Developer|Report, assign, start, resolve, close, reopen, delete|One project and three roles|Correct states, activity and actors, assigned notification|Pending first run|BLOCKED
T12|Bug CRUD and legacy route|API|Reporter|Read and edit via singular and plural paths, list, delete|Changed description, boundary title and priorities|Consistent values and 404 after deletion|Pending first run|BLOCKED
T13|Bug validation|API|Tester and project|Send invalid reports and updates|Empty, null, overlong, incorrect type, missing project, bad enum|400 or 404, no partial writes|Pending first run|BLOCKED
T14|Visibility and permissions|Security|Two testers and developers|Access others' lists, detail, changes, assignment, logs and inbox|Foreign IDs and unassigned bug|No unrelated bug exposure, admin-only assignment|Pending first run|BLOCKED
T15|Assignment failures|API|Open bug|Assign invalid and valid targets then reassign|Missing user, wrong role, same user, invalid bug|Reject bad targets, previous developer loses access|Pending first run|BLOCKED
T16|Status errors|API|Workflow participants|Attempt forbidden and out-of-order transitions|Wrong actor, missing status, bad enum, skipped states|Reject without changing status|Pending first run|BLOCKED
T17|Comments|API|Visible bug|Create, list, edit, delete, repeat and try other identities|Unicode, null, blank, overlong, missing comment|Only participants see comments and only author changes them|Pending first run|BLOCKED
T18|Untrusted data|Security|Tester and project|Store literal text, read JSON, verify row count|SQL punctuation, markup, path and shell characters|Exact data, no extra rows|Pending first run|BLOCKED
T19|Concurrency|SQL|Fresh email and two SQL contexts|Race signup and concurrent updates|Same normalized email, stale write|One 201 and one 409, stale update fails|Pending first run|BLOCKED
T20|Performance|API|Reporter|Time parallel reads|20 requests|All 200 within 10 seconds|Pending first run|BLOCKED
T21|Database outage|Failure|New process|Use unavailable local port with bounded timeout|Unavailable SQL|Startup fails within 20s, no exposed credentials|Pending first run|BLOCKED
T22|OpenAPI and desktop UI|Playwright|Live Kestrel|Inspect paths, login invalid and valid, authorize, read me, logout, refresh|Admin credentials|400 then 200, protected read, no unexpected browser errors|Pending first run|BLOCKED
T23|Mobile and offline|Playwright|375px Chromium|Expand operations, try, cancel, collapse, go offline and recover|All documented operations|Usable controls and successful reload after reconnect|Pending first run|BLOCKED
T24|Package audit|CLI|Restored solution|Check NuGet including transitive|All projects|No reported vulnerabilities|Pending first run|BLOCKED
T25|Secret review|Source|Git history|Compare old and local credential values to tracked files|Config, seed, docs and CI|No active literals, report historical values|Pending first run|BLOCKED
T26|Clean checkout|Docker|Empty SQL volume|Follow README, run full team journey|Generated local credentials|Swagger and persisted report through closure|Pending first run|BLOCKED

## Baseline

The unchanged API failed under Docker 29.10.1 with .NET SDK 8.0.428. Running `dotnet run --project DevTrack.API --urls http://127.0.0.1:7001` in an isolated copy reported CS0234 and CS0246 at SeedData.cs lines 2 and 11. Infrastructure depended on ASP.NET Core's IApplicationBuilder without the required reference. Restore also reported NU1902 for System.IdentityModel.Tokens.Jwt 7.0.3 (GHSA-59j7-ghrg-fj52). No migration or tests existed.

## Applicability

Swagger is the only frontend. There is no product CLI, upload, external HTTP service, browser application beyond Swagger, queue worker or ML/RL code. No model, training, custom CLI flag or file upload tests apply. Missing configuration is tested from an empty directory. Network tests cover offline browser navigation and SQL timeout. Special strings are exercised as data in local JSON requests. There is no server path or command execution input.
