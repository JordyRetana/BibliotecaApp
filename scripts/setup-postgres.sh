#!/bin/bash
# ============================================================
# Script de configuración inicial de PostgreSQL
# Crea la base de datos y el usuario para BibliotecaApp
# ============================================================
set -e

DB_NAME="AQUI_VA_EL_NOMBRE_DE_LA_BASE"
DB_USER="AQUI_VA_EL_USUARIO_DE_POSTGRES"
DB_PASSWORD="AQUI_VA_LA_CONTRASENA_DE_POSTGRES"

echo "=== Configurando PostgreSQL para BibliotecaApp ==="

sudo -u postgres psql << SQL
-- Crear usuario de la aplicación
DO \$\$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_catalog.pg_roles WHERE rolname = '${DB_USER}') THEN
        CREATE ROLE ${DB_USER} WITH LOGIN PASSWORD '${DB_PASSWORD}';
    END IF;
END
\$\$;

-- Crear base de datos
SELECT 'CREATE DATABASE ${DB_NAME} OWNER ${DB_USER}'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = '${DB_NAME}')\gexec

-- Otorgar privilegios
GRANT ALL PRIVILEGES ON DATABASE ${DB_NAME} TO ${DB_USER};
SQL

echo "✓ Base de datos '${DB_NAME}' y usuario '${DB_USER}' creados."
echo ""
echo "IMPORTANTE: Cambie la contraseña '${DB_PASSWORD}' en este script"
echo "  y en appsettings.Production.json antes de usar en producción."
echo ""
echo "Cadena de conexión resultante:"
echo "  Host=localhost;Port=5432;Database=${DB_NAME};Username=${DB_USER};Password=${DB_PASSWORD};"
