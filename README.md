# 🐾 VetClinic: Veterinary Clinic Appointment & Patient Tracking System

| | |
|---|---|
| **Student Number** | b211200559 |
| **Name Surname** | Kashir Ghani |
| **GitHub** | https://github.com/kashir2002/VetClinicSystem |

Project for the **Web Programlama** course (2026-2027 Fall), Sakarya University.

---

## Table of Contents
1. [About the Project](#1-about-the-project)
2. [Technologies](#2-technologies)
3. [Roles and Features](#3-roles-and-features)
4. [Architecture](#4-architecture)
5. [Database Model (ER Diagram)](#5-database-model-er-diagram)
6. [Business Rules](#6-business-rules)
7. [Screenshots](#7-screenshots)
8. [REST API](#8-rest-api)
9. [MCP Server (AI Integration)](#9-mcp-server-ai-integration)
10. [Security](#10-security)
11. [Running the Project](#11-running-the-project)

---

## 1. About the Project

VetClinic is a web application, built with **ASP.NET Core MVC (.NET 10)**, for running a veterinary clinic. It manages:

- the **services** the clinic offers (examination, vaccination, dental cleaning…) with their duration and price
- the clinic's **opening hours**
- **veterinarians**, their specialties, the services they can perform, and their weekly working hours
- **pet owners** and their **pets** (species, breed, birth date, weight)
- each pet's **vaccination records**, with upcoming and overdue doses
- **appointments**, with conflict checks, an approval process (Pending → Approved / Rejected → Completed) and exam notes

The application also offers a **REST API** and an **MCP (Model Context Protocol) server**. Through the MCP server, an AI assistant can answer questions like *"When is Pamuk's next vaccine?"* or book an appointment, using the clinic's own data and the same business rules as the website.

---

## 2. Technologies

| Area | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10 LTS), C# |
| Database | SQL Server (LocalDB) |
| ORM | Entity Framework Core (Code First, Migrations), LINQ |
| Authentication | ASP.NET Core Identity (cookie login) + Bearer token for MCP |
| AI integration | ModelContextProtocol.AspNetCore (official MCP C# SDK) |
| Front-end | Razor views, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (client-side validation) |

---

## 3. Roles and Features

The system has three roles.

### 👤 Member (pet owner)
- Registers with full name, email and password (gets the **Member** role automatically)
- Adds, edits and deletes **their own pets**
- Views their pets' **vaccination history** with status (Overdue / Due soon / Scheduled / Completed)
- **Books appointments** (pet, service, veterinarian, date and time) and sees the vets' services and working hours on the booking page
- Sees their appointments with status, price and the vet's **exam note**
- **Cancels** future Pending/Approved appointments
- Creates a personal **AI access token** to connect an AI assistant (MCP)

### 🩺 Veterinarian
- Logs in with an account created by the admin
- Sees **only their own appointments**
- **Approves or rejects** pending appointments
- **Completes** approved appointments by writing an **exam note**
- Adds and edits pets' **vaccination records**

### 🛠️ Admin
Login: `b211200559@sakarya.edu.tr` / `sau`

- **Admin panel** (dashboard): pending approvals, today's appointments, monthly revenue, counts, quick links
- Full CRUD for **services**, **specialties**, **veterinarians** (with specialties and services) and **vet working hours**
- Creates **login accounts for veterinarians**
- Edits the clinic's **opening hours**
- Sees all pets and appointments, approves or rejects any appointment
- Revenue report per service (REST API)

---

## 4. Architecture

```
                 ┌────────────────────────┐
 Browser ──────► │ MVC Controllers + Views │ ─┐
                 └────────────────────────┘  │
                 ┌────────────────────────┐  │     ┌──────────────────────┐     ┌────────────┐
 Programs ─────► │ REST API (/api/...)     │ ─┼───► │ Service layer        │ ──► │ EF Core    │ ──► SQL Server
                 └────────────────────────┘  │     │ AppointmentService   │     │ DbContext  │
                 ┌────────────────────────┐  │     │ PetService           │     └────────────┘
 AI assistant ─► │ MCP server (/mcp)       │ ─┘     └──────────────────────┘
                 └────────────────────────┘
```

All **business rules** (booking checks, approval, completion, cancellation, free slots, vaccine schedule, owner rules) live in **one place**: the service layer in the `Business` folder. The MVC pages, the REST API and the MCP tools all call the same methods, so a rule is never written twice.

### Project structure
```
VetClinic/
├── Business/        Service layer: AppointmentService, PetService, BookingResult
├── Controllers/     MVC controllers
│   └── Api/         REST API controllers
├── Data/            ApplicationDbContext, DbSeeder, Migrations
├── Dtos/            Records returned/received by the API
├── Mcp/             MCP tools, token authentication handler
├── Models/          Entities (Pet, Appointment, Veterinarian…)
├── ViewModels/      Form/page-specific models
├── Views/           Razor views
└── Areas/Identity/  Scaffolded Identity pages (Register with full name + Member role)
```

---

## 5. Database Model (ER Diagram)

The database is created with **EF Core Code First**: C# entity classes → migrations → SQL Server tables.

```mermaid
erDiagram
    APPLICATION_USER ||--o{ PET : owns
    APPLICATION_USER |o--o| VETERINARIAN : "login for"
    PET ||--o{ VACCINE_RECORD : has
    PET ||--o{ APPOINTMENT : "booked for"
    VETERINARIAN ||--o{ APPOINTMENT : handles
    SERVICE ||--o{ APPOINTMENT : "type of"
    VETERINARIAN ||--o{ AVAILABILITY : "works in"
    VETERINARIAN ||--o{ SERVICE_VETERINARIAN : offers
    SERVICE ||--o{ SERVICE_VETERINARIAN : "offered by"
    VETERINARIAN ||--o{ SPECIALTY_VETERINARIAN : has
    SPECIALTY ||--o{ SPECIALTY_VETERINARIAN : "held by"

    APPLICATION_USER {
        string Id PK
        string FullName
        string Email
        string PasswordHash
        string McpTokenHash
    }
    PET {
        int Id PK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string OwnerId FK
    }
    VACCINE_RECORD {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDoseDate
    }
    VETERINARIAN {
        int Id PK
        string FullName
        string Phone
        string UserId FK
    }
    SPECIALTY {
        int Id PK
        string Name
    }
    SERVICE {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
    }
    AVAILABILITY {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    APPOINTMENT {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartTime
        int DurationMinutes
        decimal Price
        int Status
        string ExamNote
        datetime CreatedAt
    }
    SPECIALTY_VETERINARIAN {
        int SpecialtiesId FK
        int VeterinariansId FK
    }
    SERVICE_VETERINARIAN {
        int ServicesId FK
        int VeterinariansId FK
    }
    CLINIC_HOUR {
        int Id PK
        int DayOfWeek
        bool IsOpen
        time OpenTime
        time CloseTime
    }
```

### Notes on the design
- **Owners are Identity users** (`ApplicationUser` extends `IdentityUser` with `FullName`). A member is a user with the **Member** role.
- **Many-to-many** relationships (vet ↔ specialty, vet ↔ service) use join tables that EF Core creates automatically from the navigation properties.
- **An appointment copies `DurationMinutes` and `Price`** from the service at booking time, so later price changes don't rewrite history.
- **`Status`** is an enum: `Pending, Approved, Rejected, Completed, Cancelled`.
- **Delete rules:** a service or vet that has appointments cannot be deleted (`DeleteBehavior.Restrict`), to keep the clinic's history complete.
- **`ClinicHour.DayOfWeek`** has a **unique index**: one row per weekday.

---

## 6. Business Rules

When an appointment is booked (website, API or MCP), `AppointmentService.BookAsync` checks, in order:

1. The time is **in the future**.
2. The pet exists and **belongs to the user** who is booking.
3. The service exists.
4. The veterinarian exists and **offers this service**.
5. The appointment ends on the same day. **End = start + service duration.**
6. The **clinic is open** for the whole appointment.
7. The whole appointment fits inside one of the **vet's working-hour slots**.
8. It does **not overlap** another Pending/Approved appointment of the same vet.
9. It does **not overlap** another appointment of the same pet.

If a rule fails, the user (or the AI assistant) gets a **clear reason**, e.g. *"Dr. Mehmet Kaya already has an appointment from 14:00 to 14:30."*

**Overlap formula:** two time ranges A and B overlap when `A.start < B.end && B.start < A.end`. The same formula is used for appointments, vet working hours and free-slot calculation.

Other rules:
- New appointments are **Pending**. Only the admin or the appointment's own vet can approve or reject them.
- Only **Approved** appointments can be completed, and completing requires an **exam note**.
- Members can cancel only their own **future** Pending/Approved appointments. Cancelled and rejected appointments free the time slot.
- Vet working hours must be inside the clinic's opening hours and must not overlap each other.

---

## 7. Screenshots

> Screenshots are stored in [`docs/screenshots`](docs/screenshots).

### Home page
![Home page](docs/screenshots/home.png)

### Booking an appointment
![Booking](docs/screenshots/booking.png)

### Booking conflict (rule explained to the user)
![Booking conflict](docs/screenshots/booking-conflict.png)

### Member: my appointments
![My appointments](docs/screenshots/appointments-member.png)

### Veterinarian: approve, reject, complete
![Vet appointments](docs/screenshots/appointments-vet.png)

### Exam note
![Exam note](docs/screenshots/exam-note.png)

### Pet details with vaccination schedule
![Pet details](docs/screenshots/pet-details.png)

### Admin panel
![Admin panel](docs/screenshots/admin-panel.png)

### Veterinarian form (specialties and services)
![Vet form](docs/screenshots/vet-form.png)

### Clinic opening hours
![Clinic hours](docs/screenshots/clinic-hours.png)

### Authorization: another member's pet returns 404
![404](docs/screenshots/authorization-404.png)

---

## 8. REST API

The API returns **DTOs** (never entities) as JSON, and uses standard HTTP status codes.
Protected endpoints use the normal login cookie and answer **401** (not logged in) or **403** (wrong role) instead of redirecting.

### Endpoints

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/services` | All services | Public |
| GET | `/api/vets` | All veterinarians with specialties and services | Public |
| GET | `/api/vets?specialty=surg&serviceId=1` | **LINQ filtering** by specialty name and/or service | Public |
| GET | `/api/vets/{id}` | One veterinarian | Public |
| GET | `/api/appointments/available-slots?serviceId=1&date=2026-12-09` | Free vets and times for a service on a date | Public |
| GET | `/api/appointments` | The current user's appointments | Member |
| GET | `/api/appointments/{id}` | One of the current user's appointments | Member |
| POST | `/api/appointments` | Book an appointment (same rules as the website) | Member |
| GET | `/api/pets/{id}/vaccines` | Vaccine history, upcoming and overdue doses | Owner / Staff |
| GET | `/api/reports/services?from=2026-12-01&to=2026-12-31` | Appointment count and revenue per service (**GroupBy**) | Admin |

### Status codes used

| Code | When |
|---|---|
| 200 OK | Successful GET |
| 201 Created | Appointment created (with a `Location` header) |
| 400 Bad Request | Invalid input, past date, or a booking rule failed |
| 401 Unauthorized | Not logged in |
| 403 Forbidden | Logged in without the required role |
| 404 Not Found | Unknown id, or a resource that belongs to another user |

### Example: booking an appointment

**Request**
```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "start": "2026-12-02T14:00:00"
}
```

**Response: `201 Created`**
```json
{
  "id": 4,
  "petName": "Pamuk",
  "serviceName": "Examination",
  "veterinarianName": "Dr. Mehmet Kaya",
  "start": "2026-12-02T14:00:00",
  "end": "2026-12-02T14:30:00",
  "price": 500.00,
  "status": "Pending"
}
```

**Same request again: `400 Bad Request`**
```json
{
  "error": "Dr. Mehmet Kaya already has an appointment from 14:00 to 14:30. Please choose another time."
}
```

![API POST 201 and 400](docs/screenshots/api-post-201-400.png)

### Example: vets filtered with LINQ

`GET /api/vets?specialty=surg`

![API vets](docs/screenshots/api-vets.png)

### Example: free slots

`GET /api/appointments/available-slots?serviceId=1&date=2026-12-09`

![API slots](docs/screenshots/api-slots.png)

### Example: vaccine schedule

`GET /api/pets/1/vaccines`

![API vaccines](docs/screenshots/api-vaccines.png)

### Example: revenue report (admin)

`GET /api/reports/services`

![API report](docs/screenshots/api-report.png)

---

## 9. MCP Server (AI Integration)

The application includes an **MCP server** at `/mcp` (Streamable HTTP), built with the official `ModelContextProtocol.AspNetCore` package. An AI assistant (MCP Inspector, VS Code, Claude Desktop…) can connect to it and call the clinic's functions as **tools**.

### Tools

| Tool | Parameters | What it does | Writes data? |
|---|---|---|---|
| `hizmetler` | none | Lists services with id, duration and price | No |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | Lists free veterinarians and times for a service on a date | No |
| `asi_takvimi` | `hayvanAdi` | Past, upcoming and overdue vaccinations of one of **the user's own** pets | No |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat` (HH:mm) | Creates a **Pending** appointment; if not possible, explains why | **Yes** |

The tools are thin: they call the **same service layer** (`AppointmentService`, `PetService`) as the MVC pages and the REST API.

### Authorization
- Every user can create a personal **access token** on the **AI access** page.
- Only a **SHA-256 hash** of the token is stored in the database (like a password hash).
- The `/mcp` endpoint requires `Authorization: Bearer <token>`. A custom authentication handler finds the token's owner and builds the user's identity (Id and roles).
- Requests without a valid token get **401** before any tool runs.
- The tools receive the authenticated user (`ClaimsPrincipal`), which is **hidden from the AI**, so they only return or change **that user's data**. Another member's pet is simply "not found".

### Connecting with MCP Inspector
1. Run the app and log in → **AI access** → **Generate token**.
2. Run `npx @modelcontextprotocol/inspector`.
3. Add a server: transport **Streamable HTTP**, URL `http://localhost:5226/mcp`, header `Authorization: Bearer <token>`.
4. Connect → **Tools** → run a tool.

### Screenshots

**Tool list**
![MCP tools](docs/screenshots/mcp-tools-list.png)

**uygun_saatler**
![uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)

**asi_takvimi**
![asi_takvimi](docs/screenshots/mcp-asi-takvimi.png)

**randevu_olustur: success and conflict**
![randevu_olustur](docs/screenshots/mcp-randevu-olustur.png)

**Asking an AI assistant in plain language (VS Code + GitHub Copilot)**
![Copilot answers using asi_takvimi](docs/screenshots/mcp-copilot-chat.png)
---

## 10. Security

- **Role-based authorization** with `[Authorize(Roles = ...)]` on controllers and actions; admin-only pages return *Access denied* to other roles.
- **Owner-based data access:** every query for pets, vaccines and appointments is filtered by the logged-in user (`VisiblePets()`, `VisibleAppointments()`, service-layer checks). Changing the id in the address bar (e.g. `/Pets/Details/6`) returns **404** for data that isn't yours. POST actions check again, not only the pages.
- **Over-posting protection:** `[Bind]` lists and ViewModels/DTOs; the owner of a pet is always set on the server, never taken from the form.
- **Validation on client and server:** data annotations + jQuery Validation in the browser, `ModelState` and `IValidatableObject` on the server.
- **CSRF protection:** `[ValidateAntiForgeryToken]` on all form posts; state changes (approve, reject, cancel) are POST-only.
- **Passwords and MCP tokens** are stored only as hashes.
- **No secrets in the repository:** the connection string uses Windows authentication (`Trusted_Connection=True`), so it contains no password.

---

## 11. Running the Project

**Requirements:** .NET 10 SDK, SQL Server LocalDB (installed with Visual Studio), optionally Node.js for MCP Inspector.

```bash
git clone https://github.com/kashir2002/VetClinicSystem.git
cd VetClinicSystem/VetClinic
dotnet tool install --global dotnet-ef   # once per computer
dotnet ef database update                # creates the VetClinicDb database
dotnet run
```

Or open `VetClinicSystem.slnx` in Visual Studio 2026, run `Update-Database` in the Package Manager Console, and press **F5**.

On the first start, the app automatically creates:
- the roles **Admin**, **Veterinarian**, **Member**
- the admin account: **`b211200559@sakarya.edu.tr` / `sau`**
- default clinic opening hours

The connection string is in `VetClinic/appsettings.json` (`Server=(localdb)\mssqllocaldb;Database=VetClinicDb;Trusted_Connection=True`).
