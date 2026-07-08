#!/usr/bin/env bash
# Compila o programa COBOL e o projeto .NET.
set -e

cd "$(dirname "$0")"

echo "==> Compilando COBOL (CADCLI)..."
mkdir -p api/CooperativaAlfa.Api/cobol-bin
cobc -x -I copybook -o api/CooperativaAlfa.Api/cobol-bin/CADCLI cobol/CADCLI.cbl
chmod +x api/CooperativaAlfa.Api/cobol-bin/CADCLI
echo "    OK: api/CooperativaAlfa.Api/cobol-bin/CADCLI"

echo "==> Restaurando e compilando a API (.NET)..."
dotnet build api/CooperativaAlfa.Api/CooperativaAlfa.Api.csproj
echo "    OK"

echo ""
echo "Build concluído. Para rodar a API: ./run.sh"
echo "Para rodar os testes automatizados (requer 'dotnet restore' com internet normal): dotnet test"
