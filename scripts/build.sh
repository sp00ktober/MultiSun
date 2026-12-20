#!/usr/bin/env bash
# Builds the plugins and runs the tests, which need GameDir, the folder of an installed game with BepInEx and Nebula.
# Titan Worlds and ShaderLoader must be built in ../TitanWorlds and ../shaderloader, or pass -p:TitanWorldsDist=<folder> and
# -p:ShaderLoaderDist=<folder> (or set them, with GameDir, as environment variables or in Local.props).
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/MultiSun.Nebula -c Release -nologo -v q "$@"
dotnet test tests/MultiSun.Tests -c Release -nologo "$@"
