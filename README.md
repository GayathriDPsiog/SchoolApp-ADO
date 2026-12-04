# SchoolApp – ADO.NET Full-Stack Implementation

A Student/Teacher records web application built with **ASP.NET Core Web API (.NET 9)** using **raw ADO.NET** for data access, **SQL Server**, and an **AngularJS 1.8** frontend.
Students can **read** records; Teachers can **create, read, update and delete** them. Access is secured with **JWT** and **role-based authorization**.
The API and the frontend are deployed together on **IIS Express** at `https://localhost:44310/index.html`.

---

## 1. Technology stack

| Layer | Technology |
|---|---|
| IDE | Visual Studio Community |
| Backend | ASP.NET Core Web API, .NET 9, controllers (MVC pattern) |
| Data access | ADO.NET – `Microsoft.Data.SqlClient` 6.1 (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter` + `DataSet`), no ORM |
| Database | SQL Server 2025, managed with SSMS |
| Security | JWT bearer tokens, PBKDF2 password hashing (`PasswordHasher<T>`), role-based `[Authorize]` |
| Frontend | AngularJS 1.8.3, `$http`, HTTP interceptor, Bootstrap 5 |
| Backend tests | xUnit + Moq (34 tests) |
| Frontend tests | Jasmine + Karma (ChromeHeadless), `$httpBackend` (21 tests) |
| Hosting | IIS Express (localhost) – API and frontend on one site |
| API explorer | Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI` 9.0.x) on the built-in .NET 9 OpenAPI document, with a JWT Authorize button |
| Source control | Git + GitHub |

## 2. Architecture

```
Browser  →  https://localhost:44310/index.html   (AngularJS, served by IIS Express)
   │  $http + authInterceptor adds "Authorization: Bearer <JWT>"
   ▼
ASP.NET Core Web API on IIS Express (https://localhost:44310/api/...)
   ├─ Static files: serves the frontend folder (no token needed)
   ├─ Middleware: CORS → Authentication (JWT) → Authorization (roles)
   ├─ Controllers: AuthController, RecordsController, UsersController
   ├─ Data Access Layer (ADO.NET): IUserRepository / IRecordRepository
   │      UserRepository, RecordRepository  ← raw parameterized SQL
   │      (SqlDataReader = connected, SqlDataAdapter + DataSet = disconnected)
   ▼
SQL Server – SchoolAppDb (Users, StudentRecords)
```

Controllers depend only on repository **interfaces**, so unit tests replace the database with Moq fakes.

## 3. Repository structure

```
SchoolApp-ADO/
├── db/
│   ├── 01_schema.sql              # creates SchoolAppDb, tables, keys, constraints
│   └── 02_constraint_tests.sql    # proves the constraints (inside a rolled-back transaction)
├── backend/SchoolApp/
│   ├── SchoolApp.sln
│   ├── SchoolApp.Api/
│   │   ├── Controllers/           # AuthController, RecordsController, UsersController
│   │   ├── Data/                  # ADO.NET repositories + interfaces + SQL error translator
│   │   ├── Dtos/                  # request/response shapes with validation attributes
│   │   ├── Exceptions/            # DataConflictException
│   │   ├── Models/                # User, AppRoles
│   │   ├── Services/              # TokenService (JWT), BearerSecuritySchemeTransformer (Swagger JWT button)
│   │   ├── Program.cs             # DI, JWT, CORS, static files, middleware pipeline
│   │   ├── appsettings.json       # connection string, JWT settings, CORS origins
│   │   └── SchoolApp.Api.http     # manual API test requests
│   └── SchoolApp.Api.Tests/       # xUnit + Moq tests
├── frontend/
│   ├── index.html
│   ├── app/                       # module, services, interceptor, controllers
│   ├── tests/                     # Jasmine specs
│   ├── karma.conf.js
│   └── package.json
└── docs/screenshots/              # step-by-step evidence
```

## 4. Database design

**Users** (`UserId` PK IDENTITY, `FullName`, `DateOfBirth`, `Role` CHECK Student/Teacher, `Email` UNIQUE, `PasswordHash`, `CreatedAt` DEFAULT)
**StudentRecords** (`RecordId` PK IDENTITY, `StudentId` FK → Users, `Subject`, `Marks` DECIMAL(5,2) CHECK 0–100, `ExamDate`, `CreatedBy` FK → Users)

- One user → many records (one-to-many). `Users` is referenced twice: the student a record belongs to and the teacher who created it.
- Normalized: student names are stored once in `Users` and retrieved with a `JOIN`.
- Rule enforced in the API (not expressible as an FK): `StudentId` must belong to a user whose role is *Student*.

## 5. Setup and run

**Prerequisites:** Visual Studio (ASP.NET and web development workload), .NET 9 SDK, SQL Server + SSMS, Node.js LTS, Git.

1. **Database** – open `db/01_schema.sql` in SSMS and press F5.
2. **Connection string** – in `backend/SchoolApp/SchoolApp.Api/appsettings.json`, set `Server=` to your SQL Server name (default instance: `localhost`).
3. **Frontend packages** (one time) – the page loads AngularJS from `frontend/node_modules`, so install it first:
   ```
   cd frontend
   npm install
   ```
4. **Run on IIS Express** – open `backend/SchoolApp/SchoolApp.sln`, select the **IIS Express** profile and press **Ctrl + F5**.
   The browser opens `https://localhost:44310/index.html`.
5. **Accounts** – register through the Register tab (or `SchoolApp.Api.http`). Test accounts used during development:
   - Teacher: `teacher@test.com` / `Teacher@123`
   - Student: `student@test.com` / `Student@123`

*Optional fallback:* the frontend can also be served separately with `npm start` (`http://localhost:8080`). The API's CORS policy allows that origin, but this is not needed when using IIS Express.

## 6. Deployment on IIS Express

The API and the AngularJS frontend run together on one IIS Express site.

- `Properties/launchSettings.json` – the **IIS Express** profile starts the site on `https://localhost:44310` and opens `index.html`.
- `Program.cs` serves the `frontend` folder with `UseDefaultFiles` and `UseStaticFiles` using a `PhysicalFileProvider` that points at `..\..\..\frontend` (three levels up from `SchoolApp.Api`). The folder is read in place, so there is only one copy of the frontend code.
- Static files are registered **before** CORS and authentication, so the login page loads without a token. Every `/api/*` route still requires a JWT.
- `API_BASE_URL` in `frontend/app/app.module.js` is `https://localhost:44310/api`, so the browser calls the API on the same origin.

Verified after deployment:

| Check | Result |
|---|---|
| Teacher view through IIS Express | Add form, Edit and Delete buttons shown |
| Student view through IIS Express | "Read-only view" badge, no CRUD controls |
| `GET /api/records` without a token | 401 |
| Karma frontend tests (`npm test`) | 21 of 21 pass |

Screenshots: `docs/screenshots/step15-iis-*.png`.

## 7. API endpoints

| Method | URL | Allowed | Success | Errors |
|---|---|---|---|---|
| POST | `/api/auth/register` | anyone | 201 | 400, 409 |
| POST | `/api/auth/login` | anyone | 200 + JWT | 400, 401 |
| GET | `/api/records` | Student, Teacher | 200 | 401 |
| GET | `/api/records/{id}` | Student, Teacher | 200 | 401, 404 |
| GET | `/api/records/summary` | Student, Teacher | 200 | 401 |
| POST | `/api/records` | Teacher | 201 | 400, 401, 403, 409 |
| PUT | `/api/records/{id}` | Teacher | 204 | 400, 401, 403, 404, 409 |
| DELETE | `/api/records/{id}` | Teacher | 204 | 401, 403, 404 |
| GET | `/api/users/students` | Teacher | 200 | 401, 403 |

**401** = not logged in / invalid token. **403** = logged in but wrong role.

### Disconnected data access (`SqlDataAdapter` + `DataSet`)

`GET /api/records/summary` returns the number of records, the average marks and the highest marks per subject.
`RecordRepository.GetSubjectSummary()` uses a `SqlDataAdapter` to `Fill` a `DataSet` (the adapter opens the connection, copies the rows into memory and closes the connection). The per-subject figures are then calculated on the in-memory `DataTable`, with no further database access.
All other methods use the connected `SqlDataReader` approach. `SqlDataAdapter.Fill` has no async version, so this one method is synchronous.
Verified in `SchoolApp.Api.http` (requests 11 and 12): 200 with JSON for a logged-in user, 401 without a token. Screenshots: `docs/screenshots/step16-adapter-*.png`.

### Swagger UI

An interactive API page is available at `https://localhost:44310/swagger` (Development environment only).

- The OpenAPI document comes from the built-in .NET 9 support (`AddOpenApi` / `MapOpenApi`, served at `/openapi/v1.json`). The page itself is `Swashbuckle.AspNetCore.SwaggerUI`, pinned to 9.0.x: newer major versions depend on Microsoft.OpenApi 2.x and change the OpenAPI types, so the full `Swashbuckle.AspNetCore` generator is not used.
- `Services/BearerSecuritySchemeTransformer.cs` adds a Bearer (JWT) security scheme to the document. This gives the **Authorize** button and a padlock on every endpoint.
- How to use it: run `POST /api/auth/login`, copy the token (without quotes), click **Authorize**, paste the token (without the word `Bearer`), then call any endpoint.

Verified in Swagger UI:

| Who | Request | Result |
|---|---|---|
| Teacher | `POST /api/auth/login` | 200 + token, role Teacher |
| Teacher | `GET /api/users/students` | 200 |
| Teacher | `POST /api/records` with a non-student id | 400 "StudentId must belong to a registered student." |
| Teacher | `POST /api/records` (valid) | 201, record 1004 |
| Teacher | `GET /api/records` | 200 |
| Teacher | `PUT /api/records/1004` | 204, marks changed to 92 |
| Teacher | `DELETE /api/records/1004` | 204; second delete 404 |
| Student | `POST /api/auth/login` | 200 + token, role Student |
| Student | `GET /api/records` | 200 |
| Student | `POST /api/records` | 403 |
| Student | `DELETE /api/records/9999` | 403 |
| Student | `GET /api/users/students` | 403 (Teacher only) |
| Nobody | `GET /api/records` without a token | 401 |

Screenshots: `docs/screenshots/step17-swagger-*.png`.

## 8. Testing

### Backend – xUnit + Moq (34 tests)
Visual Studio → **Test → Run All Tests**.

| Test class | Covers |
|---|---|
| `RecordsControllerTests` (16) | CRUD success, not found, invalid student, DB conflict → 409, unexpected exception propagates, role attributes (`[Authorize]`) |
| `AuthControllerTests` (6) | register stores a hash not the password, duplicate email → 409, future DOB → 400, login success/wrong password/unknown email |
| `DtoValidationTests` (8) | marks out of range, empty/null fields, invalid designation |
| `SubjectSummaryTests` (4) | summary endpoint: valid list, empty list, data-layer exception propagates, `[Authorize]` roles |

All tests follow **Arrange–Act–Assert**; Moq replaces `IRecordRepository`/`IUserRepository`, so no database is used.

### Frontend – Jasmine + Karma (21 tests)
```
cd frontend
npm test
```
In the Visual Studio PowerShell terminal, use `npm.cmd test` (PowerShell blocks `npm.ps1` under the default execution policy). Command Prompt accepts `npm test`.

| Spec | Covers |
|---|---|
| `auth.service.spec.js` | login success/401, roles, logout; interceptor adds Bearer token; 401 logs out |
| `records.controller.spec.js` | Teacher vs Student loading, create (date format), delete + confirm, 500/400/403 errors, **rendered Student vs Teacher UI** |
| `auth.controller.spec.js` | login success/failure, register, duplicate email (409) |

`$httpBackend` fakes every API call, so the backend does not need to run.

### Manual API tests
`SchoolApp.Api.http` contains requests for every endpoint, including expected 401/403/400/404 cases.

## 9. Requirement checklist

| Requirement | Where |
|---|---|
| §1 VS, Web API, SQL Server, AngularJS, IIS Express | whole solution |
| §2 Git check-in/check-out, push/pull | commit history of this repository |
| §3 ADO.NET, raw SQL, `SqlConnection`/`SqlCommand`/`SqlDataReader`/`SqlDataAdapter`, no ORM, config-injected connection string, DAL | `Data/`, `appsettings.json`; `SqlDataAdapter` + `DataSet` in `RecordRepository.GetSubjectSummary()` |
| §4/§5 Backend unit tests (≥5, valid/edge/exception) with xUnit + Moq | `SchoolApp.Api.Tests` (34) |
| §4/§5 Frontend tests (≥2 components, success/error/role UI) with Jasmine + Karma | `frontend/tests` (21) |
| §6 Deploy locally on IIS Express (API and frontend) | `Properties/launchSettings.json` → IIS Express profile; static files in `Program.cs`; section 6 above |
| §7.3 ER design, normalization, joins | `db/01_schema.sql`, `RecordRepository` JOIN |
| §7.4 Parameterized queries (SQL-injection safe) | every repository method |
| §7.4 `SqlDataAdapter` + `DataSet` (disconnected access) | `RecordRepository.GetSubjectSummary()`, `GET /api/records/summary` |
| API testing in Swagger UI (manager's request) | `/swagger`, `BearerSecuritySchemeTransformer`; section 7, "Swagger UI" |
| §8 JWT, role-based authorization, hashed passwords | `TokenService`, `Program.cs`, `[Authorize]`, `AuthController` |
| §9 Registration with Name, DOB, Designation, Email, Password | `RegisterDto`, Register form |
| §10 CRUD (Teacher) / Read (Student) | `RecordsController` |
| §11 `$http`, JWT via interceptor, role-based UI | `frontend/app/` |
| §12 Unit & regression testing | both test suites, re-run after every change |

## 10. Issues met and decisions taken

| Issue / decision | Resolution |
|---|---|
| `Microsoft.Data.SqlClient` 8.0.0 threw `PlatformNotSupportedException` on .NET 9 | Downgraded to 6.1.x, which supports .NET 9 |
| Newest JwtBearer (10.x) targets .NET 10 | Used `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.x |
| xUnit v2 marked deprecated in favour of v3 | Kept v2: fully supported by VS Test Explorer on .NET 9; migration not needed |
| AngularJS reached end of life (2022) | Used as required by the assignment (1.8.3, final release) |
| IDENTITY gaps (e.g. IDs 5, 6, 1002) | Expected SQL Server behaviour: values are not reused after rollbacks and are cached in blocks of 1000 |
| Dates shifting by one day (IST is UTC+5:30) | Frontend sends dates as `yyyy-MM-dd` strings instead of JS `Date` objects |
| IIS Express HTTPS ports must be 44300–44399 | API runs on `https://localhost:44310` under IIS Express |
| Frontend should also be deployed on IIS Express | Hosted inside the API site via static files (same origin, no second IIS site, no copied files) |
| `npm test` blocked in PowerShell (`npm.ps1` execution policy) | Use `npm.cmd test` or Command Prompt; no system setting changed |
| .NET 9 no longer ships Swashbuckle; newer Swashbuckle (10+) needs Microsoft.OpenApi 2.x | Kept the built-in OpenAPI document and added only `Swashbuckle.AspNetCore.SwaggerUI` 9.0.x for the page; JWT button added with a document transformer |
| JWT signing key in `appsettings.json` | Acceptable for local development only; production would use User Secrets / environment variables |
