You are a senior full-stack software engineer and system architect.

Your task is to design and implement a working MVP of a Partner Portal web application integrated with amoCRM.

Do not build a separate CRM.

amoCRM must remain the primary internal CRM and the source of truth for deals.

The Partner Portal is a restricted external interface that allows each partner to log in and see only the leads and deals associated with that partner.

The application must be designed so it can later become a real production system.

---

# 1. Project Goal

Build a web application where:

1. An administrator creates partner accounts.
2. Each partner receives login credentials.
3. Each partner is associated with a unique Partner ID.
4. Deals in amoCRM are associated with the same Partner ID.
5. After authentication, the partner sees only their own deals.
6. Deal statuses and other allowed information are retrieved from amoCRM.
7. Company employees continue working only in amoCRM.
8. Employees must not have to manually duplicate deal information in the Partner Portal.

Main architecture:

Partner  
↓  
React Frontend  
↓  
ASP.NET Core Backend  
↓ ↓  
PostgreSQL / amoCRM API

The frontend must never communicate directly with amoCRM.

---

# 2. Technology Stack

Use the following stack.

## Backend

- C#
- ASP.NET Core 8 Web API
- Entity Framework Core
- PostgreSQL
- ASP.NET Core Authentication / Authorization
- JWT authentication or secure HTTP-only cookie authentication
- BCrypt or ASP.NET Core PasswordHasher for password hashing
- Swagger / OpenAPI
- FluentValidation if useful
- HttpClientFactory for amoCRM API communication
- Serilog for application logging

Use dependency injection throughout the backend.

Follow clean architecture principles without overengineering the MVP.

Recommended project structure:

```text
PartnerPortal.sln

src/
    PartnerPortal.Api/
    PartnerPortal.Application/
    PartnerPortal.Domain/
    PartnerPortal.Infrastructure/

tests/
    PartnerPortal.Tests/
```

---

# 3. Frontend

Use:

- React
- TypeScript
- Vite
- React Router
- Axios or Fetch API
- TanStack Query if useful
- simple responsive CSS or a lightweight component library

Do not create an unnecessarily complex design system.

The interface should be clean, professional and simple.

---

# 4. Database

Use PostgreSQL.

Use Entity Framework Core migrations.

Minimum database entities:

## User

Fields:

```text
Id
Login
PasswordHash
Role
PartnerId
IsActive
CreatedAt
UpdatedAt
```

Role values:

```text
Admin
Partner
```

PartnerId must be nullable for Admin users.

---

## Partner

Fields:

```text
Id
Name
AmoPartnerIdentifier
AmoTag
IsActive
CreatedAt
UpdatedAt
```

`AmoPartnerIdentifier` should store the value used to identify the partner inside amoCRM.

Example:

```text
17
```

---

## StatusMapping

Fields:

```text
Id
AmoStatusId
PublicName
IsVisible
```

Example:

```text
AmoStatusId: 142547
PublicName: "Discovery Call"
```

---

## AmoCrmToken

Fields:

```text
Id
AccessToken
RefreshToken
ExpiresAt
UpdatedAt
```

Sensitive data must be protected.

Do not expose these values through the API.

For a production-oriented implementation, design the system so secrets can later be moved to a secure secret manager.

---

# 5. Optional Deal Cache

Do not make the local database the primary source of truth for deals.

amoCRM remains the primary source.

However, architecture may support a local cache table:

## LeadCache

```text
Id
AmoLeadId
PartnerId
CompanyName
Service
AmoStatusId
Price
CreatedAt
UpdatedAt
LastSyncedAt
```

For the MVP, direct retrieval from amoCRM is acceptable.

---

# 6. Partner Identification

The preferred way to associate a deal with a partner is through an amoCRM custom field.

Example field:

```text
Partner ID
```

Example deal value:

```text
Partner ID = 17
```

The local Partner record contains:

```text
Id = 17
Name = VPSville
AmoPartnerIdentifier = "17"
```

When VPSville logs in, the backend must retrieve only deals where:

```text
Partner ID = 17
```

The architecture must also support filtering by amoCRM tags.

Example:

```text
PARTNER_VPSVILLE
```

However, custom field based identification should be treated as the preferred implementation.

Create the integration layer in such a way that the filtering mechanism can later be changed without rewriting the whole application.

---

# 7. Authentication

Implement authentication.

The login form contains:

```text
Login
Password
```

Passwords must never be stored in plain text.

The backend must validate credentials and create an authenticated session.

The frontend must receive only the information required to identify the current user.

Example endpoint:

```http
POST /api/auth/login
```

Request:

```json
{
  "login": "vpsville",
  "password": "example-password"
}
```

Also implement:

```http
POST /api/auth/logout
GET /api/auth/me
```

Example `/api/auth/me` response:

```json
{
  "id": 12,
  "login": "vpsville",
  "role": "Partner",
  "partnerId": 17
}
```

Never return password hashes.

---

# 8. Authorization

Authorization is one of the most important parts of this project.

A partner must never be able to access another partner's deals.

Authorization must be enforced by the backend.

Do not rely on frontend filtering.

Example:

Authenticated user:

```text
PartnerId = 17
```

Request:

```http
GET /api/leads/123
```

If lead 123 belongs to:

```text
PartnerId = 18
```

return:

```http
403 Forbidden
```

or:

```http
404 Not Found
```

if hiding resource existence is preferred.

Never load all company deals into the frontend and filter them there.

---

# 9. amoCRM Integration

Create a dedicated integration service.

Example interface:

```csharp
public interface IAmoCrmService
{
    Task<IReadOnlyCollection<LeadDto>> GetPartnerLeadsAsync(
        string partnerIdentifier,
        CancellationToken cancellationToken);

    Task<LeadDto?> GetPartnerLeadByIdAsync(
        long leadId,
        string partnerIdentifier,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(
        CancellationToken cancellationToken);

    Task RefreshAccessTokenAsync(
        CancellationToken cancellationToken);
}
```

Use `HttpClientFactory`.

Do not put amoCRM logic directly inside controllers.

Recommended classes:

```text
AmoCrmService
AmoCrmAuthService
AmoCrmOptions
AmoCrmTokenService
```

Store configuration using:

```text
appsettings.json
environment variables
user secrets for development
```

Do not hardcode:

- client secret;
- access token;
- refresh token;
- integration ID.

---

# 10. amoCRM Authentication

Implement amoCRM OAuth 2.0 correctly.

The backend must manage:

```text
Access Token
Refresh Token
Token Expiration
```

If the access token expires:

1. detect expiration;
2. use the refresh token;
3. request a new access token;
4. save the new tokens;
5. retry the required operation if appropriate.

Do not expose amoCRM authentication tokens to the frontend.

Before implementing the integration, verify the current official amoCRM API documentation instead of assuming endpoint formats.

Do not invent undocumented endpoints.

---

# 11. Partner Dashboard

Create:

```http
GET /api/dashboard
```

For a Partner user, return statistics only for their own deals.

Example:

```json
{
  "totalLeads": 12,
  "activeLeads": 7,
  "wonDeals": 3,
  "recentLeads": []
}
```

Dashboard UI should display:

```text
Total Leads
In Progress
Won Deals
```

Then display recent leads.

Example:

```text
Customer           Service      Date          Status

Romashka LLC       SEO          01.10.2026    Discovery Call
Vector LLC         GEO          28.09.2026    Proposal Sent
Online Store X     SEO          22.09.2026    Won
```

---

# 12. My Leads

Create:

```http
GET /api/leads
```

The endpoint must automatically determine the authenticated partner.

Do not accept `partnerId` from a Partner user's query string.

Bad:

```http
GET /api/leads?partnerId=17
```

Instead:

```http
GET /api/leads
```

The backend determines:

```csharp
currentUser.PartnerId
```

and retrieves only that partner's data.

Support:

- pagination;
- status filtering;
- service filtering;
- date filtering;
- search by customer name.

Example:

```http
GET /api/leads?page=1&pageSize=20&status=proposal&search=romashka
```

---

# 13. Lead DTO

Create a public DTO containing only information partners are allowed to see.

Example:

```csharp
public sealed class PartnerLeadDto
{
    public long Id { get; init; }

    public string CustomerName { get; init; } = string.Empty;

    public string? Service { get; init; }

    public string Status { get; init; } = string.Empty;

    public decimal? Price { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}
```

Do not expose the complete raw amoCRM object to partners.

Internal comments, employee IDs, internal notes and other restricted information must not be returned.

---

# 14. Lead Details

Create:

```http
GET /api/leads/{id}
```

The backend must:

1. determine the current partner;
2. retrieve the requested amoCRM lead;
3. verify that it belongs to that partner;
4. return the public DTO.

Page content:

```text
Customer

Submission Date

Service

Current Status

Deal Value
```

Only permitted information should be visible.

---

# 15. Status Mapping

Internal amoCRM status names may not be appropriate for partners.

Implement a status mapping system.

Example:

```text
amoCRM status:
"Первичный контакт"

Partner Portal:
"Contacted"
```

Database:

```text
AmoStatusId
PublicName
```

If a status has no mapping, use a safe fallback.

Do not expose internal stage names unless explicitly configured.

---

# 16. Administrator Panel

Admin users should have access to:

```text
/admin
```

Main section:

```text
Partners
```

Display:

```text
Partner
Partner ID
Login
Number of Deals
Status
Actions
```

Example:

```text
VPSville       17      vpsville      12      Active
Partner X      18      partner-x      7      Active
```

Admin actions:

```text
Create
Edit
Deactivate
Reset Password
View Leads
```

---

# 17. Create Partner

Endpoint:

```http
POST /api/admin/partners
```

Example request:

```json
{
  "name": "VPSville",
  "login": "vpsville",
  "password": "temporary-password",
  "amoPartnerIdentifier": "17",
  "amoTag": "PARTNER_VPSVILLE"
}
```

The operation must:

1. create the Partner;
2. create the corresponding User;
3. hash the password;
4. link the User to the Partner.

Admin endpoints must be protected by role-based authorization.

Example:

```csharp
[Authorize(Roles = "Admin")]
```

---

# 18. Admin Partner Endpoints

Implement:

```http
GET    /api/admin/partners
GET    /api/admin/partners/{id}
POST   /api/admin/partners
PUT    /api/admin/partners/{id}
POST   /api/admin/partners/{id}/reset-password
POST   /api/admin/partners/{id}/deactivate
```

Physical deletion is not required.

Prefer soft deactivation.

---

# 19. Frontend Pages

Implement the following pages.

## Public

```text
/login
```

---

## Partner

```text
/dashboard
/leads
/leads/:id
```

---

## Admin

```text
/admin
/admin/partners
/admin/partners/new
/admin/partners/:id
```

Protect routes based on authentication and user role.

Remember:

Frontend route protection is for UX only.

Real authorization must still happen on the backend.

---

# 20. Partner Dashboard UI

Use a simple layout.

Top section:

```text
Hello, VPSville
```

Cards:

```text
12
Total Leads

7
In Progress

3
Won Deals
```

Below:

```text
Recent Leads
```

Table:

```text
Customer
Service
Date
Status
```

Do not make the interface look like a complex CRM.

It should look like a simple partner portal.

---

# 21. Leads Page UI

Create a table with:

```text
Customer
Service
Created
Status
Deal Value
Updated
```

Add:

```text
Search
Status filter
Service filter
Date filter
Pagination
```

Clicking a row should open the lead details page.

---

# 22. Error Handling

Create centralized backend error handling.

Use appropriate HTTP status codes:

```text
200 OK
201 Created
400 Bad Request
401 Unauthorized
403 Forbidden
404 Not Found
409 Conflict
500 Internal Server Error
```

Do not return stack traces to users.

Log detailed exceptions on the server.

---

# 23. Validation

Validate all incoming requests.

Examples:

Login:

- required;
- reasonable maximum length.

Password:

- required;
- minimum length.

Partner name:

- required.

AmoPartnerIdentifier:

- required;
- must be unique.

Login:

- must be unique.

Return structured validation responses.

---

# 24. Security Requirements

Implement at minimum:

- password hashing;
- server-side authorization;
- role-based access;
- secure token handling;
- CORS configuration;
- input validation;
- SQL injection protection through EF Core;
- no secrets in source control;
- no amoCRM tokens in frontend code;
- no password hashes in API responses;
- protection against access to other partners' records.

If JWT is used, do not store long-lived authentication tokens insecurely in browser localStorage without considering the security implications.

Prefer a secure HTTP-only cookie where appropriate.

---

# 25. Logging

Log important backend events:

```text
successful login
failed login
partner created
partner deactivated
amoCRM request failed
amoCRM authentication failed
token refresh
unauthorized access attempt
```

Do not log:

```text
passwords
access tokens
refresh tokens
sensitive personal information
```

---

# 26. Health Check

Implement:

```http
GET /health
```

Check:

```text
Application
Database
```

Optional:

```text
amoCRM connectivity
```

Do not make the whole application unhealthy only because amoCRM temporarily fails unless intentionally configured that way.

---

# 27. Swagger

Enable Swagger in development.

Document:

- authentication;
- Partner endpoints;
- Admin endpoints;
- request DTOs;
- response DTOs.

Swagger should allow easy testing of the API.

---

# 28. Testing

Create automated tests for the most important business rules.

At minimum test:

## Authentication

- valid login succeeds;
- invalid password fails;
- inactive user cannot log in.

## Authorization

Critical test:

Partner 17 cannot retrieve Partner 18's deal.

## Admin

- Partner cannot access Admin endpoints.
- Admin can create a Partner.

## Partner filtering

Given:

```text
Partner 17
Partner 18
```

Partner 17 must receive only Partner 17's deals.

---

# 29. Mock amoCRM Mode

The system must be easy to develop without permanent access to a real amoCRM account.

Create:

```csharp
IAmoCrmService
```

Then provide:

```text
AmoCrmService
MockAmoCrmService
```

Use configuration:

```json
{
  "AmoCrm": {
    "UseMock": true
  }
}
```

When mock mode is enabled, return realistic test deals.

Example:

```text
Partner 17

Romashka LLC
SEO
Discovery Call

Vector LLC
GEO
Proposal Sent
```

This is important so the whole application can be demonstrated even without live amoCRM credentials.

---

# 30. Seed Data

In development mode, create test accounts.

Admin:

```text
login: admin
```

Partner:

```text
login: vpsville
Partner ID: 17
```

Do not use weak default passwords in production.

Development seed data must be clearly marked as test data.

---

# 31. MVP Scope

Implement only the following features in the first version:

1. PostgreSQL database.
2. EF Core migrations.
3. Authentication.
4. Admin role.
5. Partner role.
6. Partner management.
7. Partner ID association.
8. amoCRM integration abstraction.
9. Mock amoCRM implementation.
10. Real amoCRM API implementation.
11. Partner lead retrieval.
12. Partner-specific filtering.
13. Dashboard.
14. Lead list.
15. Lead details.
16. Status mapping.
17. Search.
18. Filters.
19. Pagination.
20. Security.
21. Swagger.
22. Automated tests.

Do not implement unnecessary features before the MVP works.

---

# 32. Features for Future Versions

Design the architecture so the following can be added later, but do not prioritize them for the first MVP.

## Partner Lead Submission

Partner clicks:

```text
Submit Lead
```

Form:

```text
Company
Website
Contact Person
Phone
Email
Service
Comment
```

Backend creates a deal in amoCRM.

The authenticated Partner ID must be assigned automatically.

The partner must not be allowed to manually specify another Partner ID.

---

## Partner Commission

Future deal information:

```text
Deal Value
Commission Percentage
Commission Amount
Payment Status
```

Example:

```text
Deal Value:
70,000 RUB

Partner Commission:
28,000 RUB

Payment Status:
Pending
```

---

## Partner Analytics

Future dashboard metrics:

```text
Leads Submitted
Qualified Leads
Discovery Calls
Proposals
Won Deals
Conversion Rate
Revenue
Partner Commission
```

---

## Webhooks

Future synchronization:

```text
amoCRM
↓
Webhook
↓
ASP.NET Core Backend
↓
Database / Cache
↓
Partner Portal
```

The webhook endpoint must verify incoming requests according to the integration capabilities provided by amoCRM.

---

# 33. Main Business Scenario

The administrator creates:

```text
Partner:
VPSville

Partner ID:
17

Login:
vpsville
```

In amoCRM, deals belonging to VPSville contain:

```text
Partner ID = 17
```

VPSville logs in.

Backend resolves:

```csharp
currentUser.PartnerId == 17
```

The backend asks the amoCRM integration layer for deals belonging to Partner 17.

Example result:

```text
Romashka LLC
SEO
Discovery Call

Vector LLC
GEO
Proposal Sent

Company X
SEO
Won
```

These deals are displayed in the partner portal.

If an employee changes a deal status in amoCRM:

```text
Discovery Call
↓
Proposal Sent
```

the next time the portal retrieves fresh data, the partner should see:

```text
Proposal Sent
```

Employees do not manually update the Partner Portal.

---

# 34. Critical Business Rule

Never trust a Partner ID received from the browser.

The backend must derive the Partner ID from the authenticated user.

For example, never implement:

```http
GET /api/leads?partnerId=17
```

for normal Partner users.

Instead:

```csharp
var partnerId = currentUser.PartnerId;
```

Then use that value internally.

This rule must apply to:

```text
lead list
lead details
dashboard
statistics
future commission data
future lead submission
```

---

# 35. Implementation Order

Build the project in this order.

## Phase 1 - Foundation

Create:

- solution;
- projects;
- PostgreSQL integration;
- EF Core;
- entities;
- migrations;
- configuration;
- logging.

Make sure the backend starts successfully.

---

## Phase 2 - Authentication

Implement:

- User;
- Partner;
- password hashing;
- login;
- logout;
- current user;
- roles;
- authorization.

Test authentication before proceeding.

---

## Phase 3 - Partner Administration

Implement:

- partner list;
- create partner;
- edit partner;
- deactivate partner;
- reset password.

Test Admin authorization.

---

## Phase 4 - amoCRM Abstraction

Create:

```text
IAmoCrmService
MockAmoCrmService
```

Do not start with the real API.

Make the whole Partner Portal work using mock data first.

---

## Phase 5 - Partner Portal

Implement:

```text
Dashboard
My Leads
Lead Details
Filters
Search
Pagination
```

Verify that each partner sees only their own data.

---

## Phase 6 - Real amoCRM Integration

Implement:

```text
OAuth
Access Token
Refresh Token
Deal retrieval
Custom field extraction
Partner filtering
Status retrieval
```

Replace the mock implementation through dependency injection when:

```text
UseMock = false
```

---

## Phase 7 - Testing and Security

Create tests covering:

```text
authentication
authorization
partner isolation
Admin permissions
amoCRM mapping
```

Perform a final security review.

---

# 36. Code Quality Requirements

Use:

- async/await;
- CancellationToken;
- dependency injection;
- DTOs;
- interfaces;
- clear naming;
- nullable reference types;
- structured logging;
- global exception handling;
- configuration objects;
- EF Core migrations.

Avoid:

- giant controllers;
- business logic inside controllers;
- static global services;
- hardcoded secrets;
- duplicated code;
- unnecessary abstractions;
- premature microservices.

This is a single application.

Do not turn it into a microservice architecture.

---

# 37. Expected Result

At the end of development I must be able to:

1. Start PostgreSQL.
2. Start the ASP.NET Core backend.
3. Start the React frontend.
4. Log in as Admin.
5. Create a Partner.
6. Assign Partner ID 17.
7. Log in as that Partner.
8. See only Partner 17's leads.
9. Open a lead.
10. See its current status.
11. Log in as another Partner.
12. Confirm that Partner 17's leads are inaccessible.
13. Switch between Mock amoCRM and real amoCRM integration through configuration.

---

# 38. Development Workflow

Do not attempt to generate the entire project in one uncontrolled step.

Work iteratively.

For every major phase:

1. explain what will be implemented;
2. show the affected project structure;
3. implement the code;
4. verify that it compiles;
5. run available tests;
6. fix compilation or runtime errors before continuing;
7. summarize what is complete;
8. continue to the next phase.

Do not leave placeholder methods such as:

```csharp
throw new NotImplementedException();
```

inside functionality that is considered complete.

Do not claim that something works unless it has been implemented.

---

# 39. README

Create a detailed README.md containing:

## Project description

Explain that the system is a Partner Portal connected to amoCRM.

## Architecture

Explain:

```text
React
↓
ASP.NET Core
↓
PostgreSQL + amoCRM
```

## Requirements

List:

```text
.NET 8 SDK
Node.js
PostgreSQL
```

## Configuration

Explain required environment variables.

Example:

```text
ConnectionStrings__DefaultConnection

AmoCrm__BaseUrl
AmoCrm__ClientId
AmoCrm__ClientSecret
AmoCrm__RedirectUri
AmoCrm__UseMock
```

Do not put real secrets in README.

## Running locally

Provide commands to:

```text
restore backend dependencies
apply migrations
run backend
install frontend dependencies
run frontend
```

## Test users

Document development-only users.

## amoCRM setup

Explain which custom field must be created:

```text
Partner ID
```

and how it is used.

---

# 40. Final Principle

The architecture must always follow this principle:

```text
amoCRM
=
internal source of truth for deals

Partner Portal
=
restricted external interface for partners
```

A partner must only see information related to their own Partner ID.

Employees must continue managing deals inside amoCRM without duplicating work in the Partner Portal.

Start by creating the project architecture and implementing Phase 1.

Do not skip directly to frontend mockups.