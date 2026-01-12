# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

GALTA Agenda is an ASP.NET Core 8.0 MVC appointment scheduling system with OAuth authentication (Google/Facebook), Google Calendar integration, and email notifications. The application is designed for a service business to manage client appointments.

## Build and Run Commands

```bash
# Restore dependencies
dotnet restore

# Build
dotnet build

# Run in development
dotnet run

# Run in watch mode (auto-reload)
dotnet watch run

# Publish for production
dotnet publish -c Release
```

## Database Commands (Entity Framework)

```bash
# Apply migrations
dotnet ef database update

# Create a new migration
dotnet ef migrations add <MigrationName>

# Generate SQL script
dotnet ef migrations script
```

The application auto-migrates on startup (`context.Database.Migrate()` in Program.cs).

## Architecture

### Layers
- **Controllers/**: MVC controllers handling HTTP requests
  - `AccountController`: OAuth login (Google/Facebook), session management
  - `AgendaController`: Client-facing booking (requires authentication)
  - `AdminController`: Admin panel for managing reservations (requires "Admin" role)
  - `HomeController`: Public landing page

- **Services/**: Business logic layer (all injected via DI)
  - `IAgendaService`: Core scheduling logic - availability slots, reservations, date blocking
  - `IEmailService`: SMTP email notifications (confirmations, admin alerts, reminders)
  - `IGoogleCalendarService`: Google Calendar API integration for creating/deleting events

- **Models/Entities.cs**: All domain entities and ViewModels in a single file
  - `ApplicationUser`: Extended IdentityUser with profile fields
  - `Reserva`: Appointment with status workflow (Pendiente → Confirmada → Completada)
  - `Disponibilidad`: Weekly availability schedule (per day-of-week)
  - `BloqueoFecha`: Date blocking for holidays/unavailability

- **Data/ApplicationDbContext.cs**: EF Core context with seed data for default availability (Mon-Fri 9:00-18:00)

### Key Patterns
- Service interfaces are registered as scoped in Program.cs
- Google OAuth tokens stored in session for Calendar API access
- Role-based authorization: "Admin" and "User" roles created on startup
- Cookie authentication with 30-day expiration

### Configuration (appsettings.json)
- `ConnectionStrings:DefaultConnection`: SQL Server connection
- `Authentication:Google/Facebook`: OAuth credentials
- `EmailSettings`: SMTP configuration
- `SiteSettings`: Application URLs

## Database Schema

Uses SQL Server with ASP.NET Core Identity tables plus:
- `Disponibilidades`: Weekly time slots
- `BloqueosFecha`: Blocked dates
- `Reservas`: Appointments linked to users
- `Configuraciones`: Key-value system settings

## API Endpoints

The application exposes JSON endpoints for the booking calendar:
- `GET /Agenda/Horarios?fecha=YYYY-MM-DD`: Returns available time slots
- `POST /Agenda/Reservar`: Creates a reservation (expects JSON body)
- `GET /Admin/ReservasPorFecha?start=&end=`: Calendar events for admin view
