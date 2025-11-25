Digital-Wallet
A fully functional FinTech banking backend built using .NET 9, following Clean Architecture / Onion Architecture, with secure authentication, wallet management, transactions, caching, and admin features.

This project simulates real-world digital banking operations such as wallet creation, balance inquiries, money transfer, transaction history, admin controls, and more.

🚀 Features 👤 Authentication & Authorization

User registration & login using JWT

Role-based access (User / Admin)

Secure password hashing using ASP.NET Identity

Token-based protected financial operations

💳 Wallet Management

Automatically created wallets on user registration

Get wallet balance (with Redis caching)

Add money to wallet

Transfer money between users

Daily & Monthly transaction limits

Transaction status tracking (Success, Failed, Pending)

🔄 Transactions

Credit, Debit, and Transfer operations

Full transaction history

Monthly transaction filtering

Redis caching for fast data retrieval

Admin access to all transactions per user

🛒 Admin Capabilities

Get all users (cached)

View user wallet and transactions

Fetch wallet activity per user

Enforce system-wide limits & monitoring

🧰 System Design

Clean Architecture / Onion Architecture

Repository Pattern + Unit of Work

Dependency Injection everywhere

Separation of concerns (Controller ➝ Service ➝ Repository)

Robust logging via Serilog

Strong validation with FluentValidation

🧪 Testing

The application includes complete unit test coverage using:

xUnit

Moq

FluentAssertions

InMemory EF Core for service tests

Tests for:

Authentication

WalletService

AdminService

Transaction logic

Cache behavior

🧱 Technologies Used Backend

.NET 9 Web API

Entity Framework Core 9

MS SQL Server

ASP.NET Identity

JWT Authentication

AutoMapper

Serilog

FluentValidation

Redis Distributed Cache

Architecture

Onion Architecture

Repository Pattern

Unit of Work Pattern

DTOs + Services + Repositories

Testing

xUnit

Moq

FluentAssertions

EF Core InMemory Provider

🔧 Installation & Setup

Follow the steps to run the project locally.

1️⃣ Clone the repository git clone https://github.com//.git cd

2️⃣ Install Dependencies dotnet restore

3️⃣ Apply Migrations dotnet ef database update

4️⃣ Run the Application dotnet run

Then navigate to:

https://localhost:/swagger

Swagger is fully enabled for testing.

📌 API Endpoints Overview

👤 Authentication Method Endpoint Description POST /api/auth/register Register new user

POST /api/auth/login Login & receive JWT

POST /api/auth/refresh-token Refresh expired token

💳 Wallet Method Endpoint Description GET /api/wallet/balance Get user balance

POST /api/wallet/add Add money to wallet

POST /api/wallet/transfer Transfer money to another user

GET /api/wallet/transactions Transaction history

🛑 Admin Method Endpoint Description

GET /api/admin/users List users

GET /api/admin/user/{id}/transactions Get user transactions

GET /api/admin/user/{id}/wallet Get user wallet details

🛡️ Security Highlights

All passwords hashed using ASP.NET Identity

JWT with refresh tokens

Role-based access control (User/Admin)

Redis caching to prevent unnecessary DB hits

Protection from replay attacks on transactions

Daily & Monthly transfer limits



<img width="1886" height="597" alt="Screenshot (24)" src="https://github.com/user-attachments/assets/c3766f8d-5dc3-4728-903a-31d716e02d4c" />


<img width="1898" height="455" alt="Screenshot (25)" src="https://github.com/user-attachments/assets/3377e4ad-22b6-4c3c-994e-2e5719ff496f" />





