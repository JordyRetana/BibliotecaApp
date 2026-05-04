#!/bin/bash
# ============================================================
# Script de instalación y configuración de NGINX
# Para Ubuntu 22.04 LTS
# ============================================================
set -e

echo "=== Instalando NGINX ==="
sudo apt-get update -q
sudo apt-get install -y nginx

echo "=== Copiando configuración de BibliotecaApp ==="
sudo cp nginx.conf /etc/nginx/nginx.conf

echo "=== Verificando configuración de NGINX ==="
sudo nginx -t

echo "=== Habilitando y reiniciando NGINX ==="
sudo systemctl enable nginx
sudo systemctl restart nginx

echo "=== Estado de NGINX ==="
sudo systemctl status nginx --no-pager

echo ""
echo "✓ NGINX instalado y configurado correctamente."
echo "  Edite /etc/nginx/nginx.conf para ajustar las IPs de PC1 y PC2."
