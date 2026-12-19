using System;
using HarmonyLib;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly:System.Reflection.AssemblyVersion("2.1.1.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.1.1.0")]

namespace EMC.DlcGrid
{
    [BepInPlugin(Id,"EMC DLC Grid","2.1.1")]
    [BepInProcess("Overcooked2.exe")]
    public sealed class Plugin:BaseUnityPlugin
    {
        const string Id="emc.menu.dlcgrid";
        static Browser active;
        Harmony patch;
        void After(Type type,string name,string callback){
            patch.Patch(AccessTools.DeclaredMethod(type,name),postfix:new HarmonyMethod(typeof(Plugin),callback));
        }
        void Awake(){
            try{
                patch=new Harmony(Id);
                After(typeof(FrontendDLCMenu),"Show","Shown");
                After(typeof(FrontendDLCMenu),"Hide","Hidden");
                After(typeof(FrontendDLCMenu),"RefreshDLCButtons","Changed");
                After(typeof(SelectSaveDialog),"Show","SaveShown");
                After(typeof(SelectSaveDialog),"Hide","SaveHidden");
                patch.Patch(AccessTools.DeclaredMethod(typeof(T17StandaloneInputModule),"Process"),
                    prefix:new HarmonyMethod(typeof(Plugin),"Route"));
                SceneManager.activeSceneChanged+=SceneChanged;
                Logger.LogInfo("DLC card browser ready");
            }catch(Exception ex){Fail(ex);Uninstall();}
        }
        static void Shown(FrontendDLCMenu __instance,bool __result){
            if(!__result)return;
            try{
                if(active!=null && active.Owner==__instance){active.Refresh=true;return;}
                Release();active=new Browser(__instance);
            }catch(Exception ex){Fail(ex);}
        }
        static void Changed(FrontendDLCMenu __instance){
            if(active!=null && active.Owner==__instance)active.Refresh=true;
        }
        static void Hidden(FrontendDLCMenu __instance,bool __result){
            if(__result && active!=null && active.Owner==__instance)Release();
        }
        static void SaveShown(SelectSaveDialog __instance,bool __result){
            if(__result && active!=null)active.Child=__instance;
        }
        static void SaveHidden(SelectSaveDialog __instance,bool __result){
            if(__result && active!=null && active.Child==__instance)active.Child=null;
        }
        static bool Route(T17StandaloneInputModule __instance){
            try{return active==null || !active.Take(__instance);}
            catch(Exception ex){Fail(ex);return true;}
        }
        void LateUpdate(){
            if(active==null)return;
            try{
                if(!active.Owner || !active.Owner.gameObject.activeInHierarchy){Release();return;}
                active.Tick();
            }catch(Exception ex){Fail(ex);}
        }
        static void SceneChanged(Scene from,Scene to){Release();}
        static void Fail(Exception ex){
            Debug.LogError("[EMC.Grid] Restoring native menu. "+ex);
            Release();
        }
        static void Release(){
            var previous=active;active=null;
            if(previous!=null)previous.Dispose();
        }
        void Uninstall(){
            SceneManager.activeSceneChanged-=SceneChanged;
            Release();
            if(patch!=null)patch.UnpatchSelf();
            patch=null;
        }
        void OnDestroy(){Uninstall();}
    }
}
