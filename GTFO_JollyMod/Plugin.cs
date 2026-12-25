using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using JollyMod;
using UnityEngine;


[assembly: AssemblyVersion(Plugin.VERSION)]
[assembly: AssemblyFileVersion(Plugin.VERSION)]
[assembly: AssemblyInformationalVersion(Plugin.VERSION)]

namespace JollyMod;

[BepInPlugin(GUID, MOD_NAME, VERSION)]
public class Plugin : BasePlugin
{
    public const string GUID = "dev.AuriRex.gtfo.jollymod";
    public const string MOD_NAME = ManifestInfo.TSName;
    public const string VERSION = ManifestInfo.TSVersion;

    internal static ManualLogSource L;

    private static readonly Harmony _harmony = new(GUID);

    private static AssetBundle _bundle;
    
#if DEBUG
    private static Object[] _allAssetsFromBundleDebug;
#endif
    
    internal static GameObject hat;
    internal static GameObject doorSmall;
    internal static GameObject doorLarge;
    
    public override void Load()
    {
        L = Log;

        _harmony.PatchAll(Assembly.GetExecutingAssembly());

        L.LogInfo("Plugin loaded!");
    }
    
    public static void OnGameDataInit()
    {
        LoadBundle(Resources.Data.jollytfo, out _bundle);

#if DEBUG
        _allAssetsFromBundleDebug = _bundle.LoadAllAssets();
#endif

        hat = LoadAsset(_bundle, "assets/crimmisbs/prefabs/xmas_hat_parent_to_head.prefab").TryCast<GameObject>();
        doorSmall = LoadAsset(_bundle, "assets/crimmisbs/prefabs/doordeco_small.prefab").TryCast<GameObject>();
        doorLarge = LoadAsset(_bundle, "assets/crimmisbs/prefabs/doordeco_large.prefab").TryCast<GameObject>();
        
        _bundle.Unload(false);
    }
    
    public static void LoadBundle(byte[] bytes, out AssetBundle bundle)
    {
        bundle = AssetBundle.LoadFromMemory(bytes);

        DontDestroyAndSetHideFlags(bundle);
    }

    public static void DontDestroyAndSetHideFlags(UnityEngine.Object obj)
    {
        UnityEngine.Object.DontDestroyOnLoad(obj);
        obj.hideFlags = HideFlags.HideAndDontSave | HideFlags.DontUnloadUnusedAsset;
    }

    public static UnityEngine.Object LoadAsset(AssetBundle bundle, string path)
    {
        var asset = bundle.LoadAsset(path);

        DontDestroyAndSetHideFlags(asset);

        return asset;
    }
}