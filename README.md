# Warborn Website
v0.1.2

Mount & Blade Bannerlord Asia community website built with React and ASP.NET Core.

## Tech Stack
- Frontend: React + Vite (plain CSS, dark medieval theme)
- Backend: ASP.NET Core Web API (.NET 10), EF Core 9
- Database: MySQL

## Prerequisites
- Visual Studio (for backend / ASP.NET Core)
- Visual Studio Code (for frontend / React)
- DBeaver (optional, for database management)
- Node.js
- .NET 10 SDK
- MySQL

## Setup
Clone the repo

### Backend
1. Rename `WarbornWebAPI/appsettings.example.json` to `WarbornWebAPI/appsettings.json`
2. Fill in your MySQL credentials and JWT key
3. Update: `AllowedOrigins`: if your frontend runs on a different port
4. Run migrations: `dotnet ef database update`
5. Start the API: `dotnet run`

### Frontend
1. Rename `WarbornWebClient/.env.example` to `WarbornWebClient/.env`
2. Update `VITE_API_BASE` if your backend runs on a different port
3. `cd WarbornWebClient`
4. `npm install`
5. `npm run dev`

## Features (v0.1.2)
- Member registration and login (JWT auth)
- Clan system (create, join, leave, disband)
- Public member and clan browsing