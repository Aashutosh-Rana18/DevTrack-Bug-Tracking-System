# DevTrack

DevTrack is an ASP.NET Core 10 bug tracker for a local team. Testers report defects, admins assign them, and developers update their progress. The reporter can close or reopen a fix. Each bug has a discussion and an activity history. Swagger UI is the browser client.

## Run with Docker

Use Docker Desktop with Linux containers or Docker Engine and Compose v2+ on x86-64. Allow at least 4 GB for Docker and a free local port 7001. SQL Server 2022 Developer is for development and testing. Review [Microsoft's license terms](https://go.microsoft.com/fwlink/?LinkId=746388) before using the included `ACCEPT_EULA=Y` setting.

```sh
git clone https://github.com/Aashutosh-Rana18/DevTrack-Bug-Tracking-System.git
cd DevTrack-Bug-Tracking-System
```

Generate `.env` once, using one of these two options in the repository root. Keep it private and save your initial admin password in a password manager. The default local admin email in these examples is `admin@example.test`. You can change it before the first startup.

**PowerShell**

```powershell
if (Test-Path .env) { throw 'Keep your existing .env' }
$sql = "Aa1!" + [guid]::NewGuid().ToString("N")
$key = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
$admin = [guid]::NewGuid().ToString("N")
@("MSSQL_SA_PASSWORD=$sql", "JWT_SECRET=$key", "BOOTSTRAP_EMAIL=admin@example.test", "BOOTSTRAP_PASSWORD=$admin") | Set-Content .env -Encoding ascii
```

**Bash with OpenSSL**

```bash
(umask 077
 set -C
 printf 'MSSQL_SA_PASSWORD=Aa1!%s\nJWT_SECRET=%s\nBOOTSTRAP_EMAIL=admin@example.test\nBOOTSTRAP_PASSWORD=%s\n' \
   "$(openssl rand -hex 24)" "$(openssl rand -hex 32)" "$(openssl rand -hex 24)" > .env)
```

Start the stack.

```sh
docker compose up -d --build
docker compose ps
```

The API waits for SQL Server to become healthy, applies the committed migration and creates the first administrator. Allow a few more seconds for startup after the containers appear. Open [Swagger](http://127.0.0.1:7001/swagger) or the [OpenAPI specification](http://127.0.0.1:7001/swagger/v1/swagger.json). If the API exits, check `docker compose logs --tail 50 devtrack-api`. Stop it with `docker compose down`. The SQL volume persists. Keep the same SQL password when restarting.

![DevTrack Swagger UI on the running local API](docs/swagger.png)

## Try a full team workflow

For an automatic check on a **disposable local instance**, install Node.js 24 or newer and run `node scripts/smoke.mjs` from the root before removing bootstrap settings. An optional numeric argument selects a different loopback port. This uses the admin credentials in `.env`, creates two test accounts and a bug, exercises assignment through closure, and checks logout. It deletes the bug and test project. The accounts and activity records remain, and logout revokes all existing admin sessions.

To explore manually in Swagger, use **Try it out** and **Execute**. After each login paste only the returned `accessToken` into **Authorize**. To change accounts, use the dialog's **Logout** button and authorize with the next token. The button clears the browser credential. The API logout route revokes sessions on the server.

1. Log in with the bootstrap email and password. Create a project with `{"name":"Website"}` and save its ID.
2. Register two accounts with different emails. Both start as Developers. Save both user IDs. As Admin, set one user's role to Tester with `PUT /api/users/{id}/role` and `{"role":"Tester"}`. The changed user must log in again.
3. As Tester, report a bug with a title and the project ID. Save the returned bug ID.
4. As Admin, assign that bug using the Developer's numeric user ID as the entire JSON body.
5. As the assigned Developer, check notifications, add a comment and send `{"status":1}` followed by `{"status":2}`.
6. As the reporting Tester, send `{"status":3}` to close or `{"status":0}` to reopen. Read the activity endpoint to see who made each change.

After provisioning, keep the admin login somewhere safe, remove the two `BOOTSTRAP_` lines from `.env` and run `docker compose up -d` again. Seed logic never resets an existing account.

## Configuration

See [.env.example](.env.example). Compose translates the following inputs to ASP.NET Core configuration. A native process reads shell variables directly.

| Compose input | API setting | Purpose |
|---|---|---|
| MSSQL_SA_PASSWORD | ConnectionStrings__DefaultConnection | Compose builds the SQL connection string. Use the generated format to avoid quoting or delimiter issues. |
| JWT_SECRET | Jwt__Secret | Required random signing key, minimum 32 UTF-8 bytes. Rotating invalidates existing tokens. |
| BOOTSTRAP_EMAIL and BOOTSTRAP_PASSWORD | Bootstrap__Email and Bootstrap__Password | Required when there is no Admin. Choose an unused email and a password meeting registration rules. |
| API_PORT | ASPNETCORE_HTTP_PORTS | Loopback port 7001 by default, mapped to container port 8080 |
| Set in Compose | ASPNETCORE_ENVIRONMENT | Development enables Swagger. |
| appsettings.json | Jwt__Issuer, Jwt__Audience, Jwt__ExpirationInMinutes | DevTrackApp, DevTrackUsers and 120 minutes by default. Lifetime range 1–1440. |

## API reference

Send JSON and `Authorization: Bearer <accessToken>` except for registration and login. IDs are positive integers. Both `accessToken` and the original `token` field contain the same JWT. The original singular `/api/Bug` prefix also works for bug routes.

| Method and path | Request and access |
|---|---|
| POST /api/auth/register | name (1–100), email (up to 254), password (12+ characters, at most 72 UTF-8 bytes, no NUL). Returns 201, userId and token. |
| POST /api/auth/login | email and password. Returns 200, userId and token. |
| GET /api/auth/me | Current identity and role |
| POST /api/auth/logout | Revoke all tokens for this account |
| GET /api/users | Admin lists accounts without password hashes |
| PUT /api/users/{id}/role | Admin sets another user's role to Developer, Tester or Admin. Revokes that user's sessions. Reassign all their bugs before removing Developer access. |
| GET, POST /api/projects | All accounts can read the catalog. Admin creates using unique name (1–150) and optional description (up to 4000). |
| GET, PUT, DELETE /api/projects/{id} | All accounts can read. Admin replaces details or deletes an empty project. |
| GET, POST /api/bugs | List visible bugs. Tester or Admin creates with projectId, title (1–180), optional description (up to 4000) and numeric priority. |
| GET, PUT, DELETE /api/bugs/{id} | Admin, reporter and current assignee can read. Reporter or Admin replaces title, description and priority. Only Admin deletes. |
| PATCH /api/bugs/{id}/assign | Admin sends a Developer ID as a JSON number. Bug must be Open or InProgress. |
| PATCH /api/bugs/{id}/status | Send a numeric status in an object. Rules below. |
| GET /api/bugs/{id}/activity | Participants read the ordered audit trail |
| GET, POST /api/bugs/{id}/comments | Participants list or add comments with text (1–2000) |
| PUT, DELETE /api/bugs/{id}/comments/{commentId} | A participant can change or delete their own comment |
| GET /api/notifications | Assignment events for the caller's currently assigned bugs |

Priority values are 0 Low, 1 Medium (default), 2 High and 3 Critical. The assigned Developer moves 0 Open → 1 InProgress → 2 Resolved. The reporter or Admin moves Resolved → 3 Closed or reopens a Resolved or Closed bug. Assignment stays in place when reopened.

Errors use 400 for invalid data, 401 for invalid credentials or expired sessions, 403 for forbidden actions, 404 for missing or inaccessible records and 409 for duplicates, conflicting edits, invalid transitions or deletion of a nonempty project.

## Architecture

```mermaid
flowchart LR
    Client[Swagger or another HTTP client] --> API[ASP.NET Core controllers]
    API --> Auth[JWT and session validation]
    API --> Services[Authentication and bug services]
    API --> Repos[Repositories]
    Services --> Domain[Domain rules]
    Services --> Repos
    Repos --> DB[(SQL Server via EF Core)]
    Auth --> DB
```

| Directory | Contents |
|---|---|
| DevTrack.API | Program.cs, controllers, Serilog console logging, middleware and Swagger |
| DevTrack.Application | DTO validation, service logic and repository interfaces |
| DevTrack.Domain | Bug state rules, entities and enums |
| DevTrack.Infrastructure | SQL context and migrations, seed, repositories, JWT and BCrypt |
| DevTrack.Tests | xUnit tests, Kestrel host, SQL checks and Playwright journeys |
| scripts | Node.js smoke test using the running API |
| .github/workflows | Linux build, dependency audit, browser tests and Compose checks |

Infrastructure now accepts a database context and configuration during startup. This removes the previous dependency on the API host that prevented compilation. Bug mutations and their activity entries commit together. A SQL row version detects stale writes. The inbox reads real assignment events and checks current ownership.

## Automated tests and native development

On Windows use the .NET 10 SDK, Docker, PowerShell and Microsoft Edge. From the repository root, start a separate disposable SQL Server. Its port and data are independent of the Compose stack.

```powershell
$env:TEST_SQL_PASSWORD = "Aa1!" + [guid]::NewGuid().ToString("N")
$env:MSSQL_SA_PASSWORD = $env:TEST_SQL_PASSWORD
docker run --name devtrack-qa-sql --rm -d -p 127.0.0.1:14349:1433 -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD mcr.microsoft.com/mssql/server:2022-latest
Remove-Item Env:MSSQL_SA_PASSWORD
dotnet restore
dotnet build -c Release --no-restore
$env:BROWSER_CHANNEL = "msedge"
docker logs devtrack-qa-sql
```

Wait for SQL to report readiness for client connections. On Linux, leave BROWSER_CHANNEL unset and install Chromium with `pwsh DevTrack.Tests/bin/Release/net10.0/playwright.ps1 install --with-deps chromium` as in the [workflow](.github/workflows/test.yml).

```sh
dotnet test -c Release --no-build
dotnet package list --vulnerable --include-transitive --no-restore
```

Tests use a new randomly named database on 127.0.0.1:14349 and remove it during teardown. [TESTING.md](TESTING.md) contains scenarios and observed results.

To start the native API in the same PowerShell session, supply fresh local settings. Keep the bootstrap password for login.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=127.0.0.1,14349;Database=DevTrackDev;User Id=sa;Password=$env:TEST_SQL_PASSWORD;TrustServerCertificate=True"
$env:Jwt__Secret = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
$env:Bootstrap__Email = "admin@example.test"
$env:Bootstrap__Password = [guid]::NewGuid().ToString("N")
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project DevTrack.API -c Release --no-build --urls http://127.0.0.1:7010
```

Visit [native Swagger](http://127.0.0.1:7010/swagger). Stop with Ctrl+C. When finished, `docker stop devtrack-qa-sql` discards that temporary SQL instance including DevTrackDev.

## Limitations

- Intended for local team development. Public signup, a shared project catalog, HTTP on loopback, a privileged local SQL login, trusted SQL certificate and startup migrations require review before deployment.
- Use a new database. No upgrade from a manually generated legacy schema was tested. Existing secrets in old commits need rotation wherever used.
- No email is sent. Notifications are available through the API. There is no standalone frontend, worker, Redis cache, password recovery or refresh token endpoint.
- Lists are unpaged. Bug deletion removes comments. Audit rows remain in SQL but are no longer accessible through the deleted bug's route.
