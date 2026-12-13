using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;
using MelonLoader;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.PeroTools.Managers;

namespace Bubu;
public partial class Main {
    static Main windowOwner;
    bool guarded, holdEntry, opening;
    int swallowUntil=-1;
    MelonPreferences_Entry<bool> smallMode;
    MelonPreferences_Entry<string> lastRole;
    static bool GateGameInput() {
        var m=windowOwner;
        if(m==null || !m._menuAllowed) return true;
        if(m._menuOpen || m.holdEntry || m.opening || m.swallowUntil>=0) return false;
        return true;
    }
    static bool GateEventSystem(){
        if(!GateGameInput()) return false;
        var m=windowOwner;
        if(m==null || !m._menuAllowed || !m.guarded) return true;
        if(Input.GetMouseButtonDown(0) && OverEntry()){
            m.holdEntry=true;
            return false;
        }
        return true;
    }
    static Rect Entry(){

        // Shared by IMGUI and both input guards. Keep clear of the top bar and shop.
        float w=Screen.width, h=Screen.height;
        float unit=Mathf.Min(w/2560f,h/1440f);
        float width=Mathf.Round(248f*unit), height=Mathf.Round(54f*unit);
        return new Rect(Mathf.Round(w*(1818f/2560f)-width*.5f),
                        Mathf.Round(h*(127f/1440f)-height*.5f),width,height);
    }
    static bool OverEntry(){
        var p=Input.mousePosition;
        return Entry().Contains(new Vector2(p.x,Screen.height-p.y));
    }
    void InitializeWindow(){
        smallMode=_category.CreateEntry("BuBuCompact",false,"小窗");
        lastRole=_category.CreateEntry("BuBuLastRole","","上次浏览角色");
        windowOwner=this;
        try{
            void Hook(Type type,string method,string prefix) {
                var original=AccessTools.Method(type,method) ?? throw new MissingMethodException(method);
                HarmonyInstance.Patch(original,prefix:new HarmonyMethod(typeof(Main),prefix));
            }
            Hook(typeof(UnityEngine.EventSystems.EventSystem),"Update",nameof(GateEventSystem));
            foreach(var n in new[]{"Loop","SendSubmit","GetButtonUpFromUI","GetButtonDownFromUI","GetButtonFromUI","GetAxisFromUI"})
                Hook(typeof(InputManager),n,nameof(GateGameInput));
            guarded=true;
            MelonLogger.Msg("[Bubu] 1.7.0 UI · 入口与菜单输入拦截已注册");
        }catch(Exception e){MelonLogger.Warning("[Bubu] 1.7.0 菜单输入隔离未就绪，禁用窗口，保留换肤。"+e);}
    }
    void PollWindow(){
        if(!_menuAllowed || !guarded)return;
        if(swallowUntil>=0 && Time.frameCount>swallowUntil && !Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetKey(KeyCode.Escape))swallowUntil=-1; if(!_menuOpen && Input.GetMouseButtonDown(0) && OverEntry()) holdEntry=true;
        if(holdEntry && (!Input.GetMouseButton(0)||!Application.isFocused)){
            holdEntry=false;swallowUntil=Time.frameCount+1;
        }
        if(opening){opening=false;BeginWindow();}
    }
    int ActiveIndex(){
        try {
            var index=DataHelper.selectedRoleIndex;
            if(index<0)return -1;
            var config=ConfigManager.instance.GetConfigObject<DBConfigCharacter>(-1);
            var info=config?.GetCharacterInfoByIndex(index);
            var battle=info?.battleShow;
            if(string.IsNullOrEmpty(battle))return -1;
            var target=System.IO.Path.GetFileNameWithoutExtension(battle);
            if(target=="worker_girl_battle")target="char_1_worker";
            int found=Array.FindIndex(_settings,row=>row.Character.Skins.Any(opt=>opt.Textures.Any(tex=>
                string.Equals(target,tex.Target,StringComparison.OrdinalIgnoreCase) ||
                string.Equals(target,tex.Target+"_SkeletonData",StringComparison.OrdinalIgnoreCase))));
            if(found<0)found=Array.FindIndex(_settings,row=>row.Character.Name==info.cosName||row.Character.Name==info.cosName+info.characterName);
            MelonLogger.Msg($"[Bubu] 1.7.0 当前角色 {index} / {target} → {found}");
            return found;
        }catch(Exception e){MelonLogger.Warning("[Bubu] 默认浏览上次角色："+e.Message);return -1;}
    }
}