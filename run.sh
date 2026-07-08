#!/usr/bin/env bash
# Roda a API. Acesse http://localhost:5050 no navegador.
set -e
cd "$(dirname "$0")/api/CooperativaAlfa.Api"
dotnet run --urls http://localhost:5050
