# DevTrack verification

Plan written before repairs at deb3896. Each numbered row describes one scenario with multiple assertions. T01–T23 are xUnit tests. T24–T26 are separate checks.

ID | Feature | Type | Preconditions | Steps | Input | Expected result | Actual result | Pass/Fail
---|---|---|---|---|---|---|---|---
T01|JWT and BCrypt provider|Unit|Local issuer|Hash, verify and issue twice|Unicode password, wrong password|Salted hashes, distinct jti, subject, email, role, session and expiry|Distinct hashes and IDs, correct claims and expiry, accepted matching password only.|PASS
T02|Workflow rules|Unit|Status policy|Check transition matrix|All statuses and unassigned|Only open to in progress to resolved to closed, plus reopen|All 16 pairs checked, with and without assignment. Only five assigned transitions allowed.|PASS
T03|Exception middleware|Unit|Throwing delegate|Invoke middleware|Private diagnostics, timeout|Redacted 500 and 503|500 and 503 JSON responses omitted private diagnostics.|PASS
T04|Startup configuration|Failure|Empty config directory|Launch with missing or bad settings|Absent SQL, short signing key, zero lifetime, invalid bootstrap|Stop before serving, no secrets|Four launches failed before serving and named the missing or invalid setting without printing tested credentials.|PASS
T05|Migrations and seed|SQL|Fresh SQL database|Start twice, check history, roles, admin and constraints|Duplicate email and missing project|One migration, three roles, one admin, FK and uniqueness enforced|One migration, three roles and one admin after repeat seed. Startup without bootstrap also worked. Duplicate and orphan writes failed.|PASS
T06|Signup, login, logout|API|New account|Register, login, query me, logout, replay both tokens|Mixed case email, Unicode name, injected role field|Developer only, no hash returned, invalidated sessions|Developer returned with normalized email and original Unicode name. Both tokens returned 401 after logout.|PASS
T07|Invalid credentials|API|Registered email|Repeat registration and try invalid bodies|Duplicate, absent, wrong password, empty, null, long UTF-8, wrong type|409, 401 and 400|Duplicate returned 409, incorrect and unknown login 401, malformed registration or login 400.|PASS
T08|Bearer authorization|API|Swagger paths|Try each protected operation, malformed and expired token|Anonymous, one second expired|401 throughout|All 22 protected operations, the legacy list, malformed token and expired token returned 401.|PASS
T09|Manage roles|API|Admin and Developer|List, change role, reuse token, login again|Tester, invalid role, self, missing user, nonadmin|Persisted role, revoked token, invalid operations denied|Admin read accounts and changed role. Invalid role and self 400, missing 404, nonadmin 403, revoked JWT 401.|PASS
T10|Project CRUD|SQL/API|Admin and member|Create, list, follow Location, edit, delete, reread|Unicode, duplicate, long, blank, missing, nonadmin|Shared catalog, admin changes only, validated data|Created with valid Location, edited, deleted then 404. Duplicate 409, blank or long 400, unauthorized 403.|PASS
T11|Bug lifecycle|Journey|Admin, Tester, Developer|Report, assign, start, resolve, close, reopen, delete|One project and three roles|Correct states, activity and actors, assigned notification|Open through Closed then reopened. Six events with correct IDs, private assignment delivered, blocked project deletion while nonempty.|PASS
T12|Bug CRUD and legacy route|API|Reporter|Read and edit via singular and plural paths, list, delete|Changed description, boundary title and priorities|Consistent values and 404 after deletion|Legacy create, detail, list, assignment and status worked. Plural update persisted and admin deletion hid the bug.|PASS
T13|Bug validation|API|Tester and project|Send invalid reports and updates|Empty, null, overlong, incorrect type, missing project, bad enum|400 or 404, no partial writes|400 for malformed reports and edits, 404 for unknown project. One valid report retained.|PASS
T14|Visibility and permissions|Security|Two testers and developers|Access others' lists, detail, changes, assignment, logs and inbox|Foreign IDs and unassigned bug|No unrelated bug exposure, admin-only assignment|Other users saw empty lists or 404. Admin-only operations returned 403. Assignment granted scoped visibility.|PASS
T15|Assignment failures|API|Open bug|Assign invalid and valid targets then reassign|Missing user, wrong role, same user, invalid bug|Reject bad targets, previous developer loses access|Missing records 404, invalid targets 400, duplicate or incompatible role change 409. Old assignee lost visibility on reassignment.|PASS
T16|Status errors|API|Workflow participants|Attempt forbidden and out-of-order transitions|Wrong actor, missing status, bad enum, skipped states|Reject without changing status|Wrong actor 403, skipped state 409, invalid or omitted enum 400. State and activity stayed unchanged.|PASS
T17|Comments|API|Visible bug|Create, list, edit, delete, repeat and try other identities|Unicode, null, blank, overlong, missing comment|Only participants see comments and only author changes them|Participant CRUD succeeded. Nonowner edits, unrelated access and missing records 404. Invalid bodies 400.|PASS
T18|Untrusted data|Security|Tester and project|Store literal text, read JSON, verify row count|SQL punctuation, markup, path and shell characters|Exact data, no extra rows|Exact punctuation, markup and Unicode returned as a single JSON record.|PASS
T19|Concurrency|SQL|Fresh email and two SQL contexts|Race signup and concurrent updates|Same normalized email, stale write|One 201 and one 409, stale update fails|Parallel signup gave 201 and 409. Second SQL context raised DbUpdateConcurrencyException.|PASS
T20|Performance|API|Reporter|Time parallel reads|20 requests|All 200 within 10 seconds|All 20 authenticated reads returned HTTP 200 with the expected row inside the 10-second bound.|PASS
T21|Database outage|Failure|New process|Use unavailable local port with bounded timeout|Unavailable SQL|Startup fails within 20s, no exposed credentials|Unavailable SQL failed startup with SqlException inside the 20-second bound.|PASS
T22|OpenAPI and desktop UI|Playwright|Live Kestrel|Inspect paths, login invalid and valid, authorize, read me, logout, refresh|Admin credentials|400 then 200, protected read, no unexpected browser errors|OpenAPI contract matched 24 operations at 16 paths. Login 400 then 200, protected call 200, dialog logout and reload worked without unexpected console errors.|PASS
T23|Mobile and offline|Playwright|375px Chromium|Expand operations, try, cancel, collapse, go offline and recover|All documented operations|Usable controls and successful reload after reconnect|Offline navigation failed as expected. Recovery succeeded. All 24 operations expanded, entered try mode and cancelled with no page exceptions.|PASS
T24|Package audit|CLI|Restored solution|Check NuGet including transitive|All projects|No reported vulnerabilities|NuGet reported no vulnerable packages in any of five projects.|PASS
T25|Secret review|Source|Git history|Compare old and local credential values to tracked files|Config, seed, docs and CI|No active literals, report historical values|No matches across 56 tracked text files for four historical and three local credential values after README cleanup.|PASS
T26|Clean checkout|Docker|Empty SQL volume|Follow README, run full team journey|Generated local credentials|Swagger and persisted report through closure|Fresh clone served Swagger and passed the scripted workflow through Closed, six audit entries, cleanup and three rejected token replays.|PASS

## Baseline

The unchanged API failed under Docker 29.10.1 with .NET SDK 8.0.428. Running `dotnet run --project DevTrack.API --urls http://127.0.0.1:7001` in an isolated copy reported CS0234 and CS0246 at SeedData.cs lines 2 and 11. Infrastructure depended on ASP.NET Core's IApplicationBuilder without the required reference. Restore also reported NU1902 for System.IdentityModel.Tokens.Jwt 7.0.3 (GHSA-59j7-ghrg-fj52). No migration or tests existed.

## Applicability

Swagger is the only frontend. There is no product CLI, upload, external HTTP service, browser application beyond Swagger, queue worker or ML/RL code. No model, training, custom CLI flag or file upload tests apply. Missing configuration is tested from an empty directory. Network tests cover offline browser navigation and SQL timeout. Special strings are exercised as data in local JSON requests. There is no server path or command execution input.

## Verification on 25 December 2026

All 23 automated scenarios and 3 separate checks passed locally. No failures, skips or blocked rows remained. The audit commits inherit the original checkout's Git date of 13 April 2026 from deb3896. The verification date here and in the commit messages records when this work was done.

The environment used Windows x64, Git 2.56.0.windows.4, .NET SDK 10.0.405, ASP.NET and EF Core 10.0.16, Docker 29.10.1 with Compose v5.8.1, SQL Server Developer 16.0.4335.5, xUnit 2.9.3, Playwright 1.66.1, Edge 159.0.4402.78 and Node 26.13.0.

Follow the [README](README.md#automated-tests-and-native-development) to set up disposable SQL and the browser. The following commands ran from the solution root.

```sh
dotnet restore -p:NuGetAuditMode=all -warnaserror:NU1900,NU1901,NU1902,NU1903,NU1904
dotnet test -m:1 --no-restore -c Release --logger "console;verbosity=normal"
dotnet package list --vulnerable --include-transitive --no-restore
```

```text
Test Run Successful.
Total tests: 23
     Passed: 23
 Total time: 1.3163 Minutes
```

The first runnable suite passed 6 and failed 17. A concurrent rebuild hit MSB3021 and MSB3027 because the running test host held DLLs open. After that process exited and the handlers were completed, the suite passed twice, including a rerun with additional permission and bootstrap assertions.

- **T24** used the public NuGet v3 feed. This covers reported NuGet advisories, excluding operating system and container image vulnerabilities.
- **T25** reviewed all original commits and compared the known credential values against the tracked text files without printing them. The original admin password appears in 0e950a1 and 1225eeb. JWT settings and fallback keys were in 1225eeb. Rotate any credentials reused elsewhere. Published history remains intact.
- **T26** used `git clone --no-local . ../devtrack-fresh` at 725ca8f, the README's PowerShell setup, API_PORT=7002, `docker compose up -d --build`, `docker compose ps` and `node scripts/smoke.mjs 7002`. A new database volume was created. Initial connection retries were needed while SQL migrated. The native API also passed the same script on port 7010, with matching local bootstrap values. The separate verification stack was stopped with `docker compose down`.

The browser checks cover DevTrack's exposed operations and Swagger's main controls. They do not certify every third-party Swagger utility. The parallel-read check is a local smoke test. No line-coverage percentage or production throughput is claimed.
