# Documentación Técnica: Sistema de Gestión de Biblioteca


Este documento detalla la arquitectura, configuración y despliegue del Sistema de Gestión de Biblioteca desarrollado en C# con .NET 8.0. El sistema implementa una arquitectura híbrida (local y nube) con alta disponibilidad, autenticación de usuarios y generación dinámica de códigos QR.

## 1. Arquitectura del Sistema

El sistema está diseñado para operar en entornos con conectividad intermitente, priorizando la disponibilidad y la integridad de los datos.

La arquitectura se compone de los siguientes elementos principales:

*   **Backend API**: Desarrollado en ASP.NET Core Web API, proporciona los endpoints para la gestión de usuarios, libros y préstamos.
*   **Base de Datos Local**: Instancia de PostgreSQL que actúa como fuente principal de verdad (Single Source of Truth) para las operaciones diarias en la biblioteca.
*   **Base de Datos en la Nube**: Instancia de PostgreSQL alojada en Supabase, utilizada como respaldo y punto de recuperación ante desastres.
*   **Servicio de Sincronización**: Un `BackgroundService` en .NET que se ejecuta periódicamente para sincronizar de forma bidireccional los datos entre la base local y la nube.
*   **Balanceador de Carga**: NGINX configurado para distribuir el tráfico entre un servidor principal (PC1) y un servidor secundario (PC2), garantizando alta disponibilidad.

## 2. Estructura de la Solución .NET

La solución sigue los principios de la Arquitectura Limpia (Clean Architecture), separando las responsabilidades en diferentes proyectos:

| Proyecto | Descripción |
| :--- | :--- |
| `BibliotecaApp.Core` | Contiene las entidades del dominio (Modelos), interfaces (Contratos) y DTOs (Data Transfer Objects). No tiene dependencias de infraestructura. |
| `BibliotecaApp.Infrastructure` | Implementa las interfaces definidas en Core. Contiene los contextos de Entity Framework Core, repositorios y servicios externos (BCrypt, QRCoder). |
| `BibliotecaApp.Web` | Proyecto principal (API REST). Configura la inyección de dependencias, controladores, autenticación JWT y Swagger. |
| `BibliotecaApp.SyncService` | Proyecto Worker Service que ejecuta el proceso en segundo plano para la sincronización de bases de datos. |

## 3. Autenticación y Seguridad

El sistema utiliza **JSON Web Tokens (JWT)** para la autenticación y autorización basada en roles (Administrador y Estudiante).

Las contraseñas de los usuarios no se almacenan en texto plano. Se utiliza el algoritmo **BCrypt** (a través de la librería `BCrypt.Net-Next`) para generar un hash seguro con un factor de trabajo (WorkFactor) de 12.

Cuando un administrador crea un préstamo para un estudiante nuevo, el sistema genera automáticamente una contraseña temporal alfanumérica de 10 caracteres. En su primer inicio de sesión, el estudiante recibe un indicador `ContrasenaEsTemporal: true` y el sistema le obliga a cambiarla mediante el endpoint `/api/auth/cambiar-contrasena` antes de permitirle consultar sus préstamos.

## 4. Generación de Códigos QR

Para optimizar el almacenamiento en la base de datos (cumpliendo con el límite de 500MB en la nube), el sistema **no almacena imágenes de códigos QR**.

En su lugar, la base de datos almacena únicamente una cadena de texto representativa (por ejemplo, `LIBRO|ID:123` o `PRESTAMO|ID:45`). La generación visual del código QR se realiza dinámicamente en tiempo real cuando es solicitada, utilizando la librería `QRCoder`. El controlador `QrController` devuelve directamente el arreglo de bytes en formato PNG.

## 5. Sincronización Local y Nube

El proyecto `BibliotecaApp.SyncService` es responsable de mantener la consistencia de datos entre PostgreSQL local y Supabase.

El proceso se ejecuta en intervalos configurables (por defecto, cada 5 minutos) y sigue este flujo:

1.  **Verificación de Conectividad**: Comprueba el acceso a internet.
2.  **Local a Nube**: Busca registros en las tablas (Usuarios, Libros, Préstamos) donde `SincronizadoEnNube == false`. Sube estos registros a Supabase y marca la bandera como verdadera.
3.  **Nube a Local**: Descarga registros de Supabase que no existan en la base de datos local (útil en escenarios de recuperación donde el servidor local se ha reconstruido).

Para evitar conflictos, el servidor local siempre tiene prioridad de escritura. Las eliminaciones se manejan mediante "eliminación lógica" (Soft Delete) usando el campo `EliminadoLogico`, lo que permite que el estado de eliminación se propague correctamente a la nube.

## 6. Configuración por Entornos y Cadenas de Conexión

La configuración de la base de datos está desacoplada en los archivos `appsettings.json`. En lugar de utilizar una cadena de conexión monolítica, se definen parámetros individuales:

```json
"Database": {
  "Local": {
    "Host": "192.168.1.100",
    "Port": "5432",
    "Name": "biblioteca_db",
    "User": "biblioteca_user",
    "Password": "..."
  }
}
```

En tiempo de ejecución, `Program.cs` construye dinámicamente la cadena de conexión. Esto permite que en el entorno de producción (`appsettings.Production.json`) el administrador de TI solo necesite modificar la dirección IP del servidor (Host) sin alterar la estructura de la cadena.

## 7. Alta Disponibilidad con NGINX

Para asegurar la continuidad del servicio ante fallos de hardware, se proporciona una configuración de NGINX (`nginx/nginx.conf`) que actúa como proxy inverso y balanceador de carga.

La configuración define un bloque `upstream` con dos servidores:

*   `server 192.168.1.100:5000` (PC1 - Servidor Principal)
*   `server 192.168.1.101:5000 backup` (PC2 - Servidor Secundario)

La directiva `backup` instruye a NGINX para que envíe todo el tráfico a PC1. Si PC1 no responde (debido a un fallo de red o caída del servicio), NGINX redirige automáticamente y de forma transparente las solicitudes a PC2. Cuando PC1 vuelve a estar en línea, el tráfico regresa a él.

## 8. Despliegue

En la carpeta `scripts/` se incluyen utilidades Bash para facilitar el despliegue en entornos Linux (Ubuntu 22.04):

*   `setup-postgres.sh`: Crea la base de datos y el usuario en PostgreSQL.
*   `instalar-nginx.sh`: Instala NGINX y aplica la configuración de balanceo de carga.
*   `deploy-servidor.sh`: Instala dependencias (.NET 8), compila los proyectos, copia las configuraciones de producción y crea los servicios `systemd` para asegurar que la API y el servicio de sincronización se inicien automáticamente con el sistema operativo.
*   `crear-migracion.sh`: Herramienta para aplicar el esquema de Entity Framework Core a la base de datos.
