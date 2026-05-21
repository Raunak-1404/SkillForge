# SkillForge

A full-stack **Learning Management & Workforce Skill Development Platform** built with **ASP.NET Core (.NET 10)** on the backend and **Angular 21** on the frontend.

SkillForge enables organisations to manage employee learning journeys, track competencies, run assessments, issue certifications, monitor compliance, and generate workforce skill-gap reports — all through a real-time, role-based web application.

---

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Prerequisites](#prerequisites)
- [Getting Started — Backend](#getting-started--backend)
- [Getting Started — Frontend](#getting-started--frontend)
- [Key Features](#key-features)
- [API Overview](#api-overview)
- [Real-Time Communication](#real-time-communication)

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                        Client Browser                       │
│                  Angular 21 SPA (port 4200)                 │
│  Pages: Auth | Dashboard | Courses | Teams | Reports | ...  │
└────────────────────────┬────────────────────────────────────┘
                         │ HTTP/REST + SignalR WebSocket
┌────────────────────────▼────────────────────────────────────┐
│              ASP.NET Core Web API  (port 5000)              │
│  ┌──────────┐  ┌──────────┐  ┌─────────────┐  ┌────────┐  │
│  │ Auth /JWT│  │Controllers│  │  SignalR Hub │  │ QuestPDF│ │
│  └──────────┘  └──────────┘  └─────────────┘  └────────┘  │
│  ┌────────────────────────────────────────────────────────┐ │
│  │           Service Layer  (Business Logic)              │ │
│  └────────────────────────┬───────────────────────────────┘ │
│  ┌────────────────────────▼───────────────────────────────┐ │
│  │        Repository Layer  (EF Core + SQL Server)        │ │
│  └────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
                         │
┌────────────────────────▼────────────────────────────────────┐
│                  SQL Server Database                         │
│   Skillforge.Data (EF Core DbContext + Migrations)          │
│   Skillforge.Domain (Entity Models)                         │
└─────────────────────────────────────────────────────────────┘
```

The backend follows a **layered architecture**:
- **Domain layer** (`Skillforge.Domain`) — plain entity classes, no dependencies
- **Data layer** (`Skillforge.Data`) — EF Core `DbContext`, migrations
- **API layer** (`Skillforge`) — controllers, services, repositories, DTOs, JWT auth, SignalR hubs

The frontend is a standalone **Angular SPA** using:
- Lazy-loaded feature modules per domain area
- JWT interceptor for automatic token attachment
- NgRx-style state management via a store layer
- SignalR client for live notifications

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend framework | ASP.NET Core (.NET 10) |
| ORM | Entity Framework Core 10 |
| Database | Microsoft SQL Server (Express or full) |
| Authentication | JWT Bearer Tokens (BCrypt password hashing) |
| Real-time | ASP.NET Core SignalR |
| PDF generation | QuestPDF |
| Validation | FluentValidation |
| API docs | Swagger / Swashbuckle |
| Frontend framework | Angular 21 |
| UI library | Bootstrap 5 + Bootstrap Icons |
| HTTP client | Angular HttpClient + JWT interceptor |
| Real-time client | @microsoft/signalr |

---

## Project Structure

```
SkillForge/
├── Backend/                          # ASP.NET Core solution
│   ├── Skillforge.slnx               # Solution file
│   ├── Skillforge/                   # Main API project
│   │   ├── Controllers/              # REST API endpoints
│   │   ├── Service/                  # Business logic services
│   │   ├── Repository/               # Data access repositories
│   │   ├── Dto/                      # Data Transfer Objects
│   │   ├── Hubs/                     # SignalR hubs
│   │   ├── Constants/                # App-wide constants
│   │   ├── Utility/                  # Helpers & utilities
│   │   └── Program.cs                # App entry point & DI config
│   └── Skillforge.Databases/
│       ├── Skillforge.Data/          # EF Core DbContext & migrations
│       └── Skillforge.Domain/        # Entity / domain models
│
├── Frontend/                         # Angular 21 SPA
│   ├── src/
│   │   └── app/
│   │       ├── core/                 # Guards, interceptors, services, models, store
│   │       ├── pages/                # Feature pages (lazy-loaded)
│   │       │   ├── auth/
│   │       │   ├── dashboard/
│   │       │   ├── catalog/
│   │       │   ├── assessments/
│   │       │   ├── competency/
│   │       │   ├── compliance/
│   │       │   ├── enrollment/
│   │       │   ├── reports/
│   │       │   ├── teams/
│   │       │   ├── my-team/
│   │       │   ├── notifications/
│   │       │   ├── profile/
│   │       │   └── iam/
│   │       └── shared/               # Shared components & pipes
│   ├── angular.json
│   └── package.json
│
└── README.md
```

---

## Prerequisites

| Tool | Minimum version |
|------|----------------|
| .NET SDK | 10.0 |
| SQL Server | 2019+ or SQL Server Express |
| Node.js | 20+ |
| npm | 11+ |
| Angular CLI | 21+ (`npm install -g @angular/cli`) |

---

## Getting Started — Backend

### 1. Configure the environment

Create an `appsettings.json` file inside `Backend/Skillforge/`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=localhost\\SQLEXPRESS;Database=SkillForgeDB;Integrated Security=true;TrustServerCertificate=true"
  },
  "Jwt": {
    "SecretKey": "your_super_secret_key_here_at_least_50_characters_long"
  },
  "AssessmentSettings": {
    "PassingScore": 35
  },
  "AllowedHosts": "*"
}
```

> **Note:** `appsettings.json` is excluded from version control. Never commit real secrets.

### 2. Restore NuGet packages

```bash
cd Backend
dotnet restore
```

### 3. Apply database migrations

```bash
cd Backend/Skillforge.Databases/Skillforge.Data
dotnet ef database update
```

If migrations don't exist yet, generate them first:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 4. Run the API

```bash
cd Backend/Skillforge
dotnet run
```

The API will be available at `https://localhost:5000` (or the port shown in the console).  
Swagger UI: `https://localhost:5000/swagger`

---

## Getting Started — Frontend

### 1. Install dependencies

```bash
cd Frontend
npm install
```

### 2. Start the development server

```bash
ng serve
```

The app will be available at `http://localhost:4200`.  
It proxies API calls to the backend automatically when configured via a proxy.

### 3. Build for production

```bash
ng build --configuration production
```

Output is placed in `Frontend/dist/`.

---

## Key Features

- **Role-based access control** — Admin, Manager, and Employee roles with guarded routes
- **Course Catalog** — Browse, enroll, and track progress through courses and modules
- **Assessments** — Timed quizzes with auto-graded results and pass/fail thresholds
- **Competency Management** — Define and track employee skill competencies
- **Skill Gap Analysis** — Identify gaps between required and current competencies
- **Certifications** — Automatic certificate issuance upon course completion
- **Compliance Records** — Track mandatory training compliance per employee
- **Team Management** — Managers can view and manage their team's learning progress
- **Notifications** — Real-time in-app notifications via SignalR
- **Reports** — Generate and export PDF workforce reports (QuestPDF)
- **Attendance Tracking** — Log and approve attendance requests
- **Audit Logs** — Full audit trail for sensitive operations
- **Self-Assessment** — Employees can self-evaluate against competency frameworks

---

## API Overview

| Domain | Controller | Base Route |
|--------|-----------|-----------|
| Authentication | `AuthController` | `/api/auth` |
| Users | `UserController` | `/api/users` |
| Courses | `CourseController` | `/api/courses` |
| Enrollments | `EnrollmentController` | `/api/enrollments` |
| Assessments | `AssessmentController` | `/api/assessments` |
| Results | `ResultController` | `/api/results` |
| Competencies | `CompetencyController` | `/api/competencies` |
| Skill Gaps | `SkillGapController` | `/api/skillgaps` |
| Certifications | `CertificationController` | `/api/certifications` |
| Compliance | `ComplianceRecordController` | `/api/compliance` |
| Teams | `TeamController` | `/api/teams` |
| Notifications | `NotificationController` | `/api/notifications` |
| Reports | `ReportController` | `/api/reports` |
| Attendance | `AttendanceController` | `/api/attendance` |
| Audit Logs | `AuditLogController` | `/api/auditlogs` |
| Self-Assessment | `SelfAssessmentController` | `/api/selfassessments` |
| Profile Requests | `ProfileUpdateRequestController` | `/api/profile-requests` |
| Password Reset | `ForgotPasswordController` | `/api/forgot-password` |

Full interactive documentation is available at `/swagger` when running in development mode.

---

## Real-Time Communication

SkillForge uses **ASP.NET Core SignalR** for real-time features:

- Live notifications pushed to connected clients on events (new enrollment, assessment graded, etc.)
- The Angular frontend uses `@microsoft/signalr` to connect to the hub
- Hub endpoint: `/hubs/notifications`

---
