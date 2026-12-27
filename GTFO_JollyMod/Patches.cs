using System;
using System.Collections.Generic;
using Enemies;
using GameData;
using JollyMod;
using HarmonyLib;
using LevelGeneration;
using Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JollyMod;

public static class Patches
{
    public const string SP_BLOOMENABLED = "_BloomEnabled";
    internal const string XMAS_HAT_OBJ_NAME = "XMas_Hat_Parent_To_Head(Clone)";
    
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

            var position = Vector3.zero;
            var rotation = Quaternion.Euler(0, 0, 60);
            var scale = Vector3.one;

            if (data.name.Contains("Pouncer"))
            {
                rotation = Quaternion.Euler(300, 0, 0);
            }

            if (data.name.Contains("Shadow"))
            {
                Plugin.L.LogDebug("Ignoring shadow enemy, no jolly for them!!");
                return;
            }
            
            if (headOrNeck == null)
            {
                var bounds = new Bounds();
                foreach (var renderer in __result.GetComponentsInChildren<MeshRenderer>())
                {
                    bounds.Encapsulate(renderer.bounds);
                }
                
                headOrNeck = __result.transform;

                rotation = Quaternion.identity;
                
                var posMod = 1f;
                var posOffset = 0f;
                var scaleMod = 4f;
                if (data.name.Contains("Flyer_Big"))
                {
                    posMod = 1.8f;
                    rotation = Quaternion.Euler(30, 0, 0);
                    scaleMod = 5;
                }
                else if (data.name.Contains("Flyer"))
                {
                    posMod = 0.25f;
                }
                else if (data.name.Contains("SquidBoss_Big"))
                {
                    posOffset = 50f;
                    posMod = 0f;
                    scaleMod = 100f;
                }
                else if (data.name.Contains("Squid"))
                {
                    posOffset = 50f;
                    posMod = 0f;
                    scaleMod = 100f;
                }
                
                position = __result.transform.position + Vector3.up * bounds.extents.y * 0.9f * posMod + Vector3.up * posOffset;
                scale = Vector3.one * scaleMod;
                
                Plugin.L.LogDebug("Head is null!! Not very jolly ... :(");
                //return;
            }
            
            var hatClone = Plugin.GibHatNow(headOrNeck);
            var hatTrans = hatClone.transform;
            hatTrans.localPosition = position;
            hatTrans.localRotation = rotation;
            hatTrans.localScale = scale;
        }
    }
    
    //CD_EnemyHeadDestroyed.Activate
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(CD_EnemyHeadDestroyed), nameof(CD_EnemyHeadDestroyed.Activate))]
    internal static class CD_EnemyHeadDestroyed__Activate__Patch
    {
        public static void Postfix(CD_EnemyHeadDestroyed __instance)
        {
            var hat = __instance.transform.FindChild(XMAS_HAT_OBJ_NAME);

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
            if (__instance == null || __instance.IsLocallyOwned)
                return;

            var head = __instance.AnimatorBody.GetBoneTransform(HumanBodyBones.Head);

            if (head == null)
                return;
            
            if (head.FindChild(XMAS_HAT_OBJ_NAME) != null)
                return;
            
            var hatClone = Plugin.GibHatNow(head);
            var hatTrans = hatClone.transform;
            hatTrans.localPosition = Vector3.zero;
            hatTrans.localRotation = Quaternion.identity;
            hatTrans.localScale = Vector3.one * 0.9f;
        }
    }
    
    // public void ResetSystem()
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(AmbientParticles), nameof(AmbientParticles.ResetSystem))]
    internal static class AmbientParticles__ResetSystem__Patch
    {
        public static void Postfix(AmbientParticles __instance)
        {
            __instance.material.SetTexture("_MainTex", Plugin.snowflake);
            __instance.m_runtimeMaterial.SetTexture("_MainTex", Plugin.snowflake);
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
            var animatorName = __instance.m_anim.TryCast<LG_SecurityDoor_Anim>()?.m_animator?.name;
            var isBulkheadDoor = !string.IsNullOrWhiteSpace(animatorName) && animatorName.StartsWith("Bulkhead_Door_");
            
            SetupDoor(__instance.Gate.Type, __instance.transform, isBulkheadDoor ? 1.5f : 0.5f);
        }
    }
    
    private static void SetupDoor(LG_GateType gateType, Transform parent, float offsetZ = 0.5f)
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
        clone.transform.localPosition = new Vector3(0, 0, offsetZ);
            
        var clone2 = Object.Instantiate(prefab, parent);
        clone2.transform.localPosition = new Vector3(0, 0, -offsetZ);
        clone2.transform.localRotation = Quaternion.Euler(0, 180, 0);
    }

    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(CellSettingsApply), nameof(CellSettingsApply.ApplyBloomEnabled))]
    internal static class CellSettingsApply__ApplyBloomEnabled__Patch
    {
        public static void Postfix(bool value)
        {
            // Adjusting emission values in the shader because if we use the full range it gets washed out
            // but if we limit it to 10% it looks very un-jolly on bloom enabled frames ...
            Shader.SetGlobalFloat(SP_BLOOMENABLED, value ? 1f : 0f);
            Plugin.L.LogDebug($"Setting global shader param '{SP_BLOOMENABLED}' to {value}.");
        }
    }
    
    // WIP Shadow render code, seems like I am missing something - does not work o7
    /*
    private static Dictionary<IntPtr, Renderer> _shadowRenderers = new();

    private static bool TryGetOurHat(EnemyAgent __instance, out Renderer hatRenderer)
    {
        hatRenderer = null;
        var head = __instance.Anim.GetBoneTransform(HumanBodyBones.Head);

        if (head == null)
            return false;

        var hat = head.FindChild(XMAS_HAT_OBJ_NAME);

        if (hat == null)
            return false;

        hatRenderer = hat.GetComponentInChildren<Renderer>();

        if (hatRenderer == null)
            return false;
            
        return true;
    }

    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(EnemyAgent), nameof(EnemyAgent.Setup))]
    internal static class EnemyAgent__Setup__Patch
    {
        public static void Postfix(EnemyAgent __instance)
        {
            var db = __instance.EnemyData;

            if (!db.name.ContainsIgnoreCase("Shadow"))
                return;

            if (!TryGetOurHat(__instance, out var hatRenderer))
                return;

            hatRenderer.forceRenderingOff = true;
            _shadowRenderers.TryAdd(hatRenderer.Pointer, hatRenderer);
        }
    }

    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(EnemyAgent), nameof(EnemyAgent.OnDead))]
    internal static class EnemyAgent__OnDead__Patch
    {
        public static void Postfix(EnemyAgent __instance)
        {
            var db = __instance.EnemyData;

            if (!db.name.ContainsIgnoreCase("Shadow"))
                return;

            if (!TryGetOurHat(__instance, out var hatRenderer))
                return;
            
            _shadowRenderers.Remove(hatRenderer.Pointer);
        }
    }
    
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(GS_AfterLevel), nameof(GS_AfterLevel.CleanupAfterExpedition))]
    internal static class GS_AfterLevel__CleanupAfterExpedition__Patch
    {
        public static void Postfix()
        {
            _shadowRenderers.Clear();
        }
    }
    
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(RenderPipe), nameof(RenderPipe.GatherCommands))]
    internal static class RenderPipe__GatherCommands__Patch
    {
        public static void Postfix(RenderPipe __instance)
        {
            var cb = RenderPipe.s_shadowEnemyDepthCMD;
            var mat = RenderPipe.s_shadowEnemyDepthMaterial;
            
            foreach (var (_, renderer) in _shadowRenderers)
            {
                cb.DrawRenderer(renderer, mat);
            }
        }
    }
    */

    /*
    private static bool IsOurs(MaterialRef matRef)
    {
        var mat = matRef.m_material;

        if (mat.shader.name == "Standard" && mat.Pointer == Plugin.hatMaterial.Pointer)
            return true;

        return false;
    }

    // This might not be needed but just to be safe I suppose
    // Seems to break modded enemies, removing for now
    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(MaterialRef), nameof(MaterialRef.MakeUnique))]
    internal static class MaterialRef__MakeUnique__Patch
    {
        public static bool Prefix(MaterialRef __instance)
        {
            return !IsOurs(__instance);
        }
    }

    [HarmonyWrapSafe]
    [HarmonyPatch(typeof(MaterialRef), nameof(MaterialRef.Destroy))]
    internal static class MaterialRef__Destroy__Patch
    {
        public static bool Prefix(MaterialRef __instance)
        {
            return !IsOurs(__instance);
        }
    }
    */
}