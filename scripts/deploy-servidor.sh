#!/bin/bash
# ============================================================
# Script de despliegue para PC1 o PC2 (Ubuntu 22.04)
# Uso: ./deploy-servidor.sh [pc1|pc2]
# ============================================================
set -e

SERVIDOR=${1:-pc1}
APP_DIR="/opt/biblioteca"
SERVICE_NAME="biblioteca-web"
SYNC_SERVICE_NAME="biblioteca-sync"
DOTNET_VERSION="8.0"

echo "=== Desplegando BibliotecaApp en ${SERVIDOR^^} ==="

# 1. Instalar .NET 8 si no está instalado
if ! command -v dotnet &> /dev/null; then
    echo "Instalando .NET ${DOTNET_VERSION}..."
    wget -q https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb
    sudo dpkg -i /tmp/packages-microsoft-prod.deb
    sudo apt-get update -q
    sudo apt-get install -y dotnet-sdk-8.0
fi

# 2. Instalar PostgreSQL si no está instalado
if ! command -v psql &> /dev/null; then
    echo "Instalando PostgreSQL..."
    sudo apt-get install -y postgresql postgresql-contrib
    sudo systemctl enable postgresql
    sudo systemctl start postgresql
fi

# 3. Crear directorio de la aplicación
sudo mkdir -p ${APP_DIR}
sudo chown -R $USER:$USER ${APP_DIR}

# 4. Publicar la aplicación
echo "Publicando BibliotecaApp.Web..."
dotnet publish BibliotecaApp.Web/BibliotecaApp.Web.csproj \
    -c Release \
    -o ${APP_DIR}/web \
    --no-self-contained

echo "Publicando BibliotecaApp.SyncService..."
dotnet publish BibliotecaApp.SyncService/BibliotecaApp.SyncService.csproj \
    -c Release \
    -o ${APP_DIR}/sync \
    --no-self-contained

# 5. Copiar configuración de producción
echo "Copiando configuración de producción..."
cp BibliotecaApp.Web/appsettings.Production.json ${APP_DIR}/web/appsettings.Production.json
cp BibliotecaApp.SyncService/appsettings.json ${APP_DIR}/sync/appsettings.json

# 6. Crear servicio systemd para BibliotecaApp.Web
echo "Creando servicio systemd para Web API..."
sudo tee /etc/systemd/system/${SERVICE_NAME}.service > /dev/null << EOF
[Unit]
Description=BibliotecaApp Web API
After=network.target postgresql.service

[Service]
Type=simple
User=${USER}
WorkingDirectory=${APP_DIR}/web
ExecStart=/usr/bin/dotnet ${APP_DIR}/web/BibliotecaApp.Web.dll
Restart=always
RestartSec=10
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://0.0.0.0:5000
KillSignal=SIGINT

[Install]
WantedBy=multi-user.target
EOF

# 7. Crear servicio systemd para SyncService (solo en PC1)
if [ "$SERVIDOR" = "pc1" ]; then
    echo "Creando servicio systemd para SyncService (solo PC1)..."
    sudo tee /etc/systemd/system/${SYNC_SERVICE_NAME}.service > /dev/null << EOF
[Unit]
Description=BibliotecaApp Sync Service
After=network.target ${SERVICE_NAME}.service

[Service]
Type=simple
User=${USER}
WorkingDirectory=${APP_DIR}/sync
ExecStart=/usr/bin/dotnet ${APP_DIR}/sync/BibliotecaApp.SyncService.dll
Restart=always
RestartSec=30
Environment=DOTNET_ENVIRONMENT=Production
KillSignal=SIGINT

[Install]
WantedBy=multi-user.target
EOF
    sudo systemctl enable ${SYNC_SERVICE_NAME}
fi

# 8. Habilitar y arrancar servicios
sudo systemctl daemon-reload
sudo systemctl enable ${SERVICE_NAME}
sudo systemctl restart ${SERVICE_NAME}

echo ""
echo "✓ Despliegue completado en ${SERVIDOR^^}."
echo "  Web API corriendo en http://0.0.0.0:5000"
echo ""
echo "IMPORTANTE: Edite ${APP_DIR}/web/appsettings.Production.json"
echo "  y configure el Host de la base de datos local antes de usar el sistema."
