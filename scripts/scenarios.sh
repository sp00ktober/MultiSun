#!/usr/bin/env bash
# Builds MultiSun with its probe and runs the multiplayer scenarios of tests/MultiSun.Scenarios on real game instances, in Nebula's
# scenario runner. Arguments go to `dotnet test`, e.g. --filter "Name~MS04". macOS and Linux (":" separates the plugin folders).
#
# Set, as environment variables or in Local.props (the names are those of Directory.Build.props):
#   GameDir             the game, with BepInEx and Nebula, which the build references
#   TitanWorldsDist     TitanWorlds' plugin folder
#   ShaderLoaderDist    ShaderLoader's plugin folder
#   NebulaScenariosDir  the NebulaScenarios folder of a Nebula checkout that has the scenario runner (README: "Scenarios of
#                       other mods"), with its launcher.json, which starts the game instances
# Optional: NebulaDir, NebulaApiDir (Nebula's plugin folders, default under GameDir).
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
for name in GameDir TitanWorldsDist ShaderLoaderDist NebulaScenariosDir; do
  [[ -n "${!name:-}" ]] || { echo "$name is not set, see the head of $0" >&2; exit 1; }
  [[ -d "${!name}" ]] || { echo "$name: ${!name} is not a folder" >&2; exit 1; }
done
export GameDir TitanWorldsDist ShaderLoaderDist NebulaScenariosDir

# The probe builds MultiSun, its edits and its Nebula plugin as well.
dotnet build "$root/src/MultiSun.NebulaProbe/MultiSun.NebulaProbe.csproj" -c Release -nologo -v q

# What the instances load: TitanWorlds, ShaderLoader and MultiSun with its probe, each folder under the name it has here.
plugin="$root/runs/scenarios/MultiSun"
mkdir -p "$plugin"
rm -f "$plugin"/*.dll
cp "$root"/src/MultiSun/bin/MultiSun.dll "$root"/src/MultiSun.Edits/bin/MultiSun.Edits.dll \
  "$root"/src/MultiSun.Nebula/bin/MultiSun.Nebula.dll "$root"/src/MultiSun.NebulaProbe/bin/MultiSun.NebulaProbe.dll "$plugin/"
export DSP_TEST_PLUGINS="$TitanWorldsDist:$ShaderLoaderDist:$plugin"

dotnet test "$root/tests/MultiSun.Scenarios" -nologo "$@"
