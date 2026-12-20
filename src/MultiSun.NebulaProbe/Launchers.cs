using System.Globalization;
using HarmonyLib;
using MultiSun.Dyson;
using UnityEngine;

namespace MultiSun.NebulaProbe;

// Ejectors and silos of a test world: building them, aiming them, and giving them power.
internal static class Launchers
{
    private const int EjectorItem = 2311, SiloItem = 2312, SailBulletItem = 1501, RocketItem = 1503, Loaded = 200;

    internal static string Power()
    {
        PowerSwitch.On = true;
        return "power on";
    }

    // The silo window's sun button, as it sets the target.
    internal static string Silo(int planetId, int siloId, int slot)
    {
        SiloTargets.Set(planetId, siloId, slot);
        return $"silo {planetId} {siloId} -> {slot}";
    }

    // The ejector window's own path: open it for the ejector, cycle to the sun, press the orbit button.
    internal static string Ejector(int ejectorId, int slot, int orbit)
    {
        var ui = UIRoot.instance.uiGame;
        ui.ejectorWindow.ejectorId = ejectorId;
        ui.OpenEjectorWindow();
        for (var i = 0; i < 8 && EjectorWindowPatches.ViewedSlot != slot; i++)
        {
            EjectorWindowPatches.CycleEjector(ui.ejectorWindow);
        }
        AccessTools.Method(typeof(UIEjectorWindow), "OnSetOrbit").Invoke(ui.ejectorWindow, new object[] { orbit });
        return $"ejector {ejectorId} view {EjectorWindowPatches.ViewedSlot} orbit {orbit}";
    }

    // A finished ejector or silo as the build tool leaves one, east meters from the local player, without the tool's checks or the
    // player's inventory, loaded with sails or rockets. Returns its id among the ejectors or silos.
    internal static string Build(string kind, float east)
    {
        var itemId = kind == "ejector" ? EjectorItem : SiloItem;
        var planet = GameMain.localPlanet;
        var factory = planet.factory;
        var player = GameMain.mainPlayer.position;
        var spot = player + Maths.SphericalRotation(player, 0f) * new Vector3(east, 0f, 0f);
        var position = spot.normalized * planet.data.QueryModifiedHeight(spot);
        var rotation = Maths.SphericalRotation(position, 0f);
        var prebuild = new PrebuildData
        {
            protoId = (short)itemId,
            modelIndex = (short)LDB.items.Select(itemId).prefabDesc.modelIndex,
            pos = position,
            pos2 = position,
            rot = rotation,
            rot2 = rotation
        };
        factory.BuildFinally(GameMain.mainPlayer, factory.AddPrebuildDataWithComponents(prebuild));
        var entity = factory.entityPool[LastEntity(factory, itemId)];
        if (entity.ejectorId > 0)
        {
            ref var ejector = ref factory.factorySystem.ejectorPool[entity.ejectorId];
            ejector.bulletId = SailBulletItem;
            ejector.bulletCount = Loaded;
            return entity.ejectorId.ToString(CultureInfo.InvariantCulture);
        }
        ref var silo = ref factory.factorySystem.siloPool[entity.siloId];
        silo.bulletId = RocketItem;
        silo.bulletCount = Loaded;
        return entity.siloId.ToString(CultureInfo.InvariantCulture);
    }

    private static int LastEntity(PlanetFactory factory, int itemId)
    {
        for (var i = factory.entityCursor - 1; i >= 1; i--)
        {
            if (factory.entityPool[i].id == i && factory.entityPool[i].protoId == itemId)
            {
                return i;
            }
        }
        throw new System.InvalidOperationException($"no building of item {itemId} was built");
    }
}
