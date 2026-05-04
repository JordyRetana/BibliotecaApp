#!/bin/bash
# ============================================================
# Script para crear y aplicar migraciones de Entity Framework Core
# Ejecutar desde la raíz de la solución BibliotecaApp/
# ============================================================
set -e

export PATH=$PATH:/home/ubuntu/.dotnet

echo "=== Instalando herramienta dotnet-ef (si no está instalada) ==="
dotnet tool install --global dotnet-ef 2>/dev/null || dotnet tool update --global dotnet-ef
export PATH=$PATH:$HOME/.dotnet/tools

echo "=== Creando migración inicial ==="
dotnet ef migrations add InitialCreate \
    --project BibliotecaApp.Infrastructure/BibliotecaApp.Infrastructure.csproj \
    --startup-project BibliotecaApp.Web/BibliotecaApp.Web.csproj \
    --context ApplicationDbContext \
    --output-dir Migrations

echo "=== Aplicando migración a la base de datos local ==="
dotnet ef database update \
    --project BibliotecaApp.Infrastructure/BibliotecaApp.Infrastructure.csproj \
    --startup-project BibliotecaApp.Web/BibliotecaApp.Web.csproj \
    --context ApplicationDbContext

echo "✓ Migración aplicada exitosamente."
echo ""
echo "Para aplicar en la base de datos de Supabase (nube):"
echo "  Cambie la cadena de conexión en appsettings y ejecute:"
echo "  dotnet ef database update --context CloudDbContext ..."
