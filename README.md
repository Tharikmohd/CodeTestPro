# CodeTestPro — Assessment Platform (MCQ + Coding)

Full-stack technical assessment web application built with **ASP.NET Core 10.0 (MySQL + EF Core + Repository/Service Layers + ClosedXML + JWT)** and **React + TypeScript + Vite**.

## Features Implemented
- **Role-Based Authentication**:
  - **Student Login**: Email + 6-digit OTP (supports SMTP via `backend/appsettings.json`, plus instant Dev OTP preview when SMTP is not configured).
  - **Admin Login**: Email + Password (seeded default: `admin@codetestpro.com` / `Admin@123`).
- **Student Onboarding & Topic Selection**:
  - Students complete basic details (`Name`, `Dept`, `College`, `Year`, `Batch`) after first OTP login.
  - Topic selection cards for **Python**, **C++**, and **C#** redirecting to the topic-specific assessment page.
- **Assessment Workspace & Auto-Grading**:
  - Timed assessment with MCQ section and Coding Challenge section.
  - Live **Run Custom Input** & **Run Sample Tests** in the code editor (uses local `dotnet` / `python` / `g++` when installed, or Piston API fallback).
  - Automatic grading on submission for both MCQs and Coding (sample + hidden test cases), redirecting immediately to the **Marks Report** page.
- **Admin Dashboard**:
  - **Student Details**: Searchable table of all registered students and their profile details.
  - **MCQ Creation (2 Options)**:
    1. **Create Manually** via form.
    2. **Bulk Import** via **Excel (`.xlsx` / `.csv`)** upload (with downloadable sample template) OR **Google Sheet URL**.
  - **Coding Questions**: Create coding problems with sample and hidden test cases.
  - **Overall Marks & Excel Export**: View all student scores and download the overall marks report as `.xlsx`.

## Running the App

### 1. MySQL Database
Ensure MySQL is running and update `ConnectionStrings:DefaultConnection` in `backend/appsettings.json` if needed (default: `Server=localhost;Port=3306;Database=codetestpro;User=root;Password=root;`). Tables and seed data are created automatically on startup.

### 2. Backend (`http://localhost:5171`)
```powershell
cd backend
dotnet run
```

### 3. Frontend (`http://localhost:5173`)
```powershell
cd frontend
npm install
npm run dev
```

## Deployment (Vercel + Backend Host)
1. **Database**: Provision a managed MySQL database (e.g., Aiven, Railway MySQL, or Azure MySQL).
2. **Backend (`backend/`)**: Deploy using `backend/Dockerfile` on Railway, Render, or Fly.io, and set the environment variables from `backend/.env.example` (including `Frontend__Url=https://your-app.vercel.app`).
3. **Frontend (`frontend/`)**: Import the repo into **Vercel**, set **Root Directory** to `frontend`, and add environment variable:
   - `VITE_API_URL=https://your-backend-domain.com/api`
   (`frontend/vercel.json` handles SPA routing rewrites automatically.)
