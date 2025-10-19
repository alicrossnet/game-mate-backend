# GameMateAPI
  GameMate API is a modular .NET 8 Web API built with clean architecture principles.
  It provides a secure, maintainable, and extensible backend foundation using Entity Framework Core, ASP.NET Identity, and Serilog.

# Architecture
  This project follows a clean architecture with clear separation of concerns.

# Core Projects

1. **GameMateAPI**
    - Main Web API and entry point
    - Handles HTTP requests, dependency injection, and middleware configuration

2. **GameMateAPI.Application**
    - Contains business logic and service layer implementations
    - Defines interfaces and application-specific rules

3. **GameMateAPI.Domain**
    - Contains core domain entities, enums, and core business logic
    - No external dependencies or framework references
4. **GameMateAPI.Infrastructure**
    - Responsible for database context, Identity, logging, and integration layers
    - Implements EF Core and Serilog setup
    - Includes database seeding for roles and admin users

5. **GameMateAPI.Shared**
    - Contains DTOs, constants, and shared helper classes
    - Used across layers to maintain consistency and reusability

# Prerequisites
    - .NET 8 SDK
    - SQL Server (LocalDB or full version)
    - Visual Studio or Visual Studio Code
    - Optional: Docker Desktop for containerized deployment

# Configuration
  Update the appsettings.json file in the GameMateAPI project with your connection string and admin user credentials.
  Each environment can override configuration using:
    - appsettings.Development.json
    - appsettings.Staging.json
    - appsettings.Production.json

# Logging (Serilog)
  Serilog is used for structured logging.
  The configuration includes:
      - Console logging for all levels
      - SQL Server sink for error-level logs
      - Automatic creation of the Logs table if it does not exist
  Configuration for Serilog can be adjusted from the appsettings.json file.

# Identity and Database Seeding
  GameMate API uses ASP.NET Core Identity for authentication and role-based authorization.
  Default roles are seeded from the Role enum in the Domain layer:
    - Super Admin
    - Admin
    - House Officer
  The default admin account credentials are configured under the AdminUser section in the appsettings.json file.
  The seeding process ensures roles and admin user are created automatically during application startup in development and staging environments.

# Entity Framework Core
  -  To create a new migration, run:
       ```
      dotnet ef migrations add InitialIdentityMigration --project GameMateAPI.Infrastructure --startup-project GameMateAPI
       ```
  - To update the database, run:
       ```
      dotnet ef database update --project GameMateAPI.Infrastructure --startup-project GameMateAPI
       ```
  - Migrations and seeding also execute automatically on startup in non-production environments.

# Key Features
  - Clean architecture implementation
  - Entity Framework Core and ASP.NET Identity integration
  - Serilog-based structured logging (console and SQL Server sinks)
  - Automatic role and admin user seeding
  - Environment-specific configuration handling
  - Modular, scalable, and maintainable design
