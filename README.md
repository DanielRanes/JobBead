# JobSiteBEAD

An ASP.NET Core MVC job board web application built with Entity Framework Core, cookie-based authentication, role authorization (`Admin` and `User`), CV and application management, XML job export, ScottPlot charts, and NUnit tests.

## Features

### User (`User` role)
- **Authentication & Registration:** User registration with validation (`RegistC`) and cookie login (`LoginC`).
- **Job Browsing & Filtering:** View active job postings, filter by category or keyword across job fields, and inspect a ScottPlot pie chart of active jobs per category (`UserNavController`).
- **Job Details & Actions:** Inspect full job details (`ViewJob`), apply to active positions (requires a completed CV), bookmark/remove favorites (`ToggleFav`), and export a job listing as an XML file (`ExportJobXml`).
- **CV Management:** Create and update a CV with contacts, introduction, experience, and education (`OwnCV` / `SaveCv`).
- **Applications, Notifications & Account:** Track application history with status and job-activity filters, mark/clear status notifications, and delete the user's own account (`OwnMessages`, `DeleteOrMarkMessagesSeen`, `DeleteOwnAccount`).

### Admin (`Admin` role)
- **Jobs Dashboard & Analytics:** Filter jobs (`all`, `active`, `inactive`), enforce expiration and 7-day pre-deadline edit locks, and view a ScottPlot bar chart of applicants per job (`AdminNavController`, `JobService`).
- **Job & Category CRUD:** Add, edit, and delete job listings and categories (`AdminFunctionController`).
- **Application Review:** Filter incoming applications (`all`, `active`, `inactive`), inspect applicant CVs, and accept or reject applications (updating notification state).
- **User Management:** View users, update usernames or roles (`User` / `Admin`), remove conflicting applications when promoting a user to `Admin`, delete users, or delete a non-sole admin account.

## Project Structure (from shared files)

- `Program.cs` — DI setup (`BeadJobsDB`, `IJobService` / `JobService`), cookie authentication (`LoginPath = "/LoginC/Login"`, 1-hour expiration), and MVC routing.
- `Controllers/` — `HomeController`, `LoginC`, `RegistC`, `UserNavController`, `UserFunctionController`, `AdminNavController`, `AdminFunctionController`.
- `Services/` — `IJobService` and `JobService` (querying, filtering, creation/expiration rules, deactivating/cleaning up expired jobs, and rejecting pending applications on inactive jobs).
- `Views/` — Razor views and Bootstrap layouts (`User_L.cshtml`, `Admin_L.cshtml`) for login/registration, user pages, and admin pages.
- `JobSiteBeadTESTS/` — NUnit unit tests covering `RegistC.CheckRegist` (`RegistC_2.cs`).

## Setup & Running

1. **Configure database connection:** Ensure `DefaultConnection` is configured in your app settings (avoid committing real credentials or secrets to GitHub).
2. **Restore & run the web app:**
   ```bash
   dotnet restore
   dotnet run
