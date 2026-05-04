# Sistema de Gestión de Biblioteca

Este es un sistema de gestión para una biblioteca desarrollado en C# con .NET, utilizando una arquitectura híbrida local + nube con PostgreSQL.

## Arquitectura

- **Backend**: ASP.NET Core Web API / MVC
- **Base de Datos Local**: PostgreSQL
- **Base de Datos en la Nube**: Supabase (PostgreSQL)
- **Sincronización**: BackgroundService en .NET
- **Balanceo de Carga**: NGINX
- **Autenticación**: JWT / Cookies con roles (Administrador, Estudiante) y BCrypt para contraseñas.
- **Generación de Códigos QR**: Librería QRCoder o similar.

## Estructura de Proyectos
- `BibliotecaApp.Web`: Interfaz web y API.
- `BibliotecaApp.Core`: Modelos de dominio e interfaces.
- `BibliotecaApp.Infrastructure`: Contexto de Entity Framework Core, repositorios, y servicios externos (QR, Hashing).
- `BibliotecaApp.SyncService`: Servicio en segundo plano para sincronización local-nube.

## Requisitos
- .NET 8.0 SDK
- PostgreSQL Server
- NGINX (para producción)
