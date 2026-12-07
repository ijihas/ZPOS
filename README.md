# POS SaaS

Multi-tenant point-of-sale SaaS for laundries, supermarkets and restaurants.
Modular-monolith .NET 10 API + offline-first React client. See [docs/architecture.md](docs/architecture.md).

## Prerequisites
- [.NET SDK 10](https://dotnet.microsoft.com/download) (10.0.x)
- [Node.js](https://nodejs.org/) 20.19+ / 22.12+ (developed on 24) and npm
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (PostgreSQL, integration tests)

## 1. Database
```bash
docker compose up -d          # PostgreSQL 17 on localhost:5432, db "possaas", postgres/postgres
```

## 2. API (backend/)
```bash
cd backend
dotnet tool restore           # installs the local dotnet-ef tool
dotnet restore
dotnet build
dotnet ef database update --project src/PosSaas.Infrastructure --startup-project src/PosSaas.Api
dotnet run --project src/PosSaas.Api --launch-profile http
```
API: http://localhost:5045 — try `GET /health` (includes a database check) and `GET /api/orders/ping`.
OpenAPI document (Development): http://localhost:5045/openapi/v1.json

Add a migration after changing entities:
```bash
dotnet ef migrations add <Name> --project src/PosSaas.Infrastructure --startup-project src/PosSaas.Api --output-dir Persistence/Migrations
```

Tests (integration tests start their own PostgreSQL container, so Docker must be running):
```bash
dotnet test
```

## 3. Frontend (frontend/)
```bash
cd frontend
npm install
npm run dev                   # http://localhost:5173 — /api and /hubs are proxied to :5045
npm run build                 # type-check + production build
```

## Layout
```
backend/   .NET solution (PosSaas.slnx): Api host, SharedKernel, Infrastructure,
           Core/*, Modules/* (shop), Integrations/*, tests/*
frontend/  Vite + React + TS: app/, shared/, core/, modules/, integrations/
docs/      architecture notes
```
