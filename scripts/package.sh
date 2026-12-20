#!/usr/bin/env bash
# Builds the plugins and packs them for Thunderstore into dist/package. The version is the plugin project's. Needs what the
# build needs (GameDir, TitanWorldsDist, ShaderLoaderDist, see the README). MultiSun.NebulaProbe is not packed.
set -euo pipefail
cd "$(dirname "$0")/.."
rm -rf dist/MultiSun
mkdir -p dist/MultiSun
dotnet build src/MultiSun.Nebula -c Release -nologo -v q "$@"
for plugin in MultiSun MultiSun.Edits MultiSun.Nebula; do
  cp "src/$plugin/bin/$plugin.dll" dist/MultiSun/
done
dotnet tool restore
dotnet tool run tcli build --package-version "$(dotnet msbuild src/MultiSun -getProperty:Version)"
