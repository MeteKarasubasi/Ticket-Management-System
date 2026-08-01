Front-end (UI)

ASP.NET Core MVC (Razor Views) – hızlı geliştirme, server-render, SEO ve basit deployment.

HTMX + Alpine.js – React’siz canlı filtre/arama, modal, inline update gibi dinamik davranışlar.

SignalR JS client – gerçek zamanlı bildirimler.

Tailwind CSS (veya Bootstrap) – sade ve hızlı stil.

Chart.js – dashboard grafikler.

SPA istersen alternatif: React + TypeScript + Vite + React Router + TanStack Query + React Hook Form + shadcn/ui + Tailwind; backend yine ASP.NET Core Web API olur. Fakat bu projede Razor+HTMX daha az karmaşık.

Back-end

.NET 8 / ASP.NET Core MVC + Web API (aynı projede API endpoint’leri de açabilirsin)

EF Core (SQL Server provider) – ORM ve Migration’lar

ASP.NET Identity – kullanıcı/rol/şifre yönetimi

FluentValidation – is kuralları/DTO doğrulama

AutoMapper – Entity ⇄ DTO eşlemeleri

Serilog (+ sink: Console/File/Seq/SQL) – logging

SignalR – gerçek zamanlı bildirim

MediatR (opsiyonel) – CQRS/bağımlılık azaltma

Stateless (opsiyonel) – iş emri durum makinesi (Bekliyor→Onaylandı→…)

Hangfire (opsiyonel) – zaman aşımı/gecikme işlerini periyodik kontrol eden background job’lar

MiniProfiler (opsiyonel) – performans görünürlüğü

Database

Microsoft SQL Server 2019/2022

EF Core Migrations (Code-First)

Temel tablolar: Users, Roles, UserRoles, Permissions (ops.), Requests, RequestNotes, Notifications, RequestHistory (audit)