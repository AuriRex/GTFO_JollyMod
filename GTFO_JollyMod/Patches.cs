using Enemies;
using GameData;
using JollyMod;
using HarmonyLib;
using LevelGeneration;
using Player;
using UnityEngine;

namespace JollyMod;

public static class Patches
{
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(GameDataInit), nameof(GameDataInit.Initialize))]
    internal static class GameDataInit__Initialize__Patch
    {
        public static void Postfix()
        {
            Plugin.OnGameDataInit();
        }
    }
    
    //EnemyPrefabManager.BuildEnemyPrefab(data);
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(EnemyPrefabManager), nameof(EnemyPrefabManager.BuildEnemyPrefab))]
    internal static class EnemyPrefabManager__BuildEnemyPrefab__Patch
    {
        public static void Postfix(ref GameObject __result, EnemyDataBlock data)
        {
            Plugin.L.LogDebug($"Decorating {data.name} (pID: {data.persistentID})");

            var isHeadRemoved = data.ModelDatas[0].HeadScale.x <= 0.1f;
            
            var enemyAgent = __result.GetComponentInChildren<EnemyAgent>(includeInactive: true);
            var headOrNeck = enemyAgent?.Anim?.GetBoneTransform(isHeadRemoved ? HumanBodyBones.Neck : HumanBodyBones.Head);

            if (headOrNeck == null)
            {
                Plugin.L.LogWarning("Head is null!! Not very jolly ... :(");
                return;
            }
            
            var hatClone = Object.Instantiate(Plugin.hat, headOrNeck);
            hatClone.transform.localPosition = Vector3.zero;
            hatClone.transform.localRotation = Quaternion.Euler(0, 0, 60);
        }
    }
    
    //CD_EnemyHeadDestroyed.Activate
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(CD_EnemyHeadDestroyed), nameof(CD_EnemyHeadDestroyed.Activate))]
    internal static class CD_EnemyHeadDestroyed__Activate__Patch
    {
        public static void Postfix(CD_EnemyHeadDestroyed __instance)
        {
            var hat = __instance.transform.FindChild("XMas_Hat_Parent_To_Head(Clone)");

            if (hat == null)
                return;
            
            hat.gameObject.SetActive(false);
            // Could maybe turn it into a physics prop here and make it pop off like helmets in PD2 ig? xd
        }
    }
    
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(PlayerAgent), nameof(PlayerAgent.Setup))]
    internal static class PlayerAgent__Setup__Patch
    {
        public static void Postfix(PlayerAgent __instance)
        {
            if (__instance.IsLocallyOwned)
                return;
            
            // TODO: Players
        }
    }
    
    // public void Setup(LG_Gate gate)
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(LG_WeakDoor), nameof(LG_WeakDoor.Setup))]
    internal static class LG_WeakDoor__Setup__Patch
    {
        public static void Postfix(LG_WeakDoor __instance)
        {
            SetupDoor(__instance.Gate.Type, __instance.transform);
        }
    }
    
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(LG_SecurityDoor), nameof(LG_SecurityDoor.Setup))]
    internal static class LG_SecurityDoor__Setup__Patch
    {
        public static void Postfix(LG_SecurityDoor __instance)
        {
            SetupDoor(__instance.Gate.Type, __instance.transform);
        }
    }
    
    private static void SetupDoor(LG_GateType gateType, Transform parent)
    {
        var prefab = gateType switch
        {
            LG_GateType.Small => Plugin.doorSmall,
            LG_GateType.Medium => Plugin.doorLarge,
            _ => null,
        };

        if (prefab == null)
            return;
        
        var clone = Object.Instantiate(prefab, parent);
        clone.transform.localPosition = new Vector3(0, 0, 0.5f);
            
        var clone2 = Object.Instantiate(prefab, parent);
        clone2.transform.localPosition = new Vector3(0, 0, -0.5f);
        clone2.transform.localRotation = Quaternion.Euler(0, 180, 0);
    }
}