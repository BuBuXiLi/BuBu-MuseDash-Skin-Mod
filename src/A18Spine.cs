using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSpine;
using Il2CppSpine.Unity;
using MelonLoader;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace Bubu;
public partial class Main
{
    // Independent Harmony state, scoped by asset and verified original skeleton.
    private static class A18Spine
    {
        const string Original="30683AB871C2F532426E2FB1890CFE7426FC4336583AFBFDC6DADB640D7918F8";
        const string Target="char_9_amiya";
        static SkinSettings row;
        static bool failed, log;
        static bool Selected => !failed && row?.Active?.IsPreset==true;
        static readonly Dictionary<IntPtr,Pages> cache=new();
        [ThreadStatic] static Read pending;
        sealed class Read { internal Read Parent; internal bool Supplied; }
        static byte[] Bytes(string name)
        {
            using var stream=typeof(Main).Assembly.GetManifestResourceStream("Bubu.A18."+name)
                ?? throw new FileNotFoundException(name);
            using var ms=new MemoryStream();
            stream.CopyTo(ms);
            var data=ms.ToArray();
            string expected=name switch {
                "A18-Cosmic-Solo.atlas" => "3897877B17DDAE7DC77E7BEA1945D8A03CB130C82602F2464871EE60D9A8855E",
                "A18-Cosmic-Solo.skel" => "3C74CE6C7816776780B9C342B00D9FAA7AEDDB1EE3DFECC284A4DE5BBC281FEF",
                "amiya_spine_trial_a18.png" => "8307DFBEA0302C6DD36AF4FF74CCE2517B44CDA77B9414FFB60A73BD5B18CD73",
                "char_9_amiya.png" => "E583EF679D07DB63FBAF8AAA610CA7E82919943EE78F3B72ACC360E2721A16F3",
                _ => throw new InvalidDataException(name)
            };
            if(Convert.ToHexString(SHA256.HashData(data))!=expected) throw new InvalidDataException("R17 hash: "+name);
            return data;
        }
        static string Hash(Il2CppStructArray<byte> bytes) =>
            Convert.ToHexString(SHA256.HashData((ReadOnlySpan<byte>)bytes));

        sealed class Pages
        {
            internal SkeletonDataAsset Owner;
            internal Il2CppReferenceArray<AtlasAssetBase> Old;
            internal SpineAtlasAsset Atlas;
            TextAsset labels;
            readonly Texture2D[] textures=new Texture2D[2];
            readonly Material[] materials=new Material[2];
            internal void Create(Material source)
            {
                string[] files={"char_9_amiya.png","amiya_spine_trial_a18.png"};
                var lines=Encoding.UTF8.GetString(Bytes("A18-Cosmic-Solo.atlas")).Replace("\r","").Split('\n');
                int count=0;
                for(int i=0;i<lines.Length;i++)
                {
                    if(!lines[i].EndsWith(".png",StringComparison.Ordinal))continue;
                    int n=count++;
                    if(n>=2 || lines[i]!=files[n])throw new InvalidDataException("Atlas page: "+lines[i]);
                    // PMA pixels are delivered unchanged. Inherit the game's Spine shader and blend settings.
                    var t=textures[n]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    t.hideFlags=HideFlags.DontUnloadUnusedAsset;
                    if(!ImageConversion.LoadImage(t,Bytes(files[n]),true) || t.width!=2048 ||
                        t.height!=(n==0?1024:2048))throw new InvalidDataException(files[n]);
                    t.name="__mdsrc_a18_r17_"+n;
                    t.filterMode=FilterMode.Bilinear;
                    t.wrapMode=TextureWrapMode.Clamp;
                    lines[i]=t.name+".png";
                    var m=materials[n]=new Material(source);
                    m.hideFlags=HideFlags.DontUnloadUnusedAsset;
                    m.name=t.name;
                    m.mainTexture=t;
                }
                if(count!=2)throw new InvalidDataException("A18 missing page");
                labels=new TextAsset(string.Join("\n",lines)){hideFlags=HideFlags.DontUnloadUnusedAsset};
                Atlas=ScriptableObject.CreateInstance<SpineAtlasAsset>();
                Atlas.hideFlags=HideFlags.DontUnloadUnusedAsset;
                Atlas.atlasFile=labels;
                var list=new Il2CppReferenceArray<Material>(2);
                list[0]=materials[0];list[1]=materials[1];Atlas.materials=list;
                var data=Atlas.GetAtlas();
                if(data==null || data.pages.Count!=2)throw new InvalidDataException("Atlas parse failed");
                for(int i=0;i<2;i++){
                    var page=data.pages[i];
                    var mat=page.rendererObject?.TryCast<Material>();
                    if(mat==null || mat!=materials[i] || mat.mainTexture!=textures[i] || page.name!=textures[i].name+".png")
                        throw new InvalidDataException("Material mismatch: "+files[i]);
                    MelonLogger.Msg($"[A18] {files[i]} -> {page.name} PMA {mat.shader?.name}");
                }
            }
            internal void Dispose()
            {
                if(Atlas!=null)UObj.Destroy(Atlas);
                if(labels!=null)UObj.Destroy(labels);
                foreach(var m in materials)if(m!=null)UObj.Destroy(m);
                foreach(var t in textures)if(t!=null)UObj.Destroy(t);
            }
        }

        internal static void Install(Main owner)
        {
            row=Array.Find(owner._settings,r=>r.Character.Id=="amiya");
            try{
                var type=typeof(SkeletonDataAsset);
                HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(A18Spine),name);
                owner.HarmonyInstance.Patch(AccessTools.Method(type,"ReadSkeletonData",new[]{typeof(Il2CppStructArray<byte>),typeof(AttachmentLoader),typeof(float)}),prefix:Hook(nameof(Supply)));
                owner.HarmonyInstance.Patch(AccessTools.Method(type,"GetSkeletonData",new[]{typeof(bool)}),prefix:Hook(nameof(Prepare)),finalizer:Hook(nameof(Finish)));
                owner.HarmonyInstance.Patch(AccessTools.Method(type,"GetAnimationStateData",Type.EmptyTypes),prefix:Hook(nameof(Sync)));
                MelonLogger.Msg("[A18] BuBu 1.7.2 寰宇独奏 R17 ready");
            }catch(Exception e){failed=true;MelonLogger.Warning("[A18] hooks: "+e);}
        }
        static bool TargetAsset(SkeletonDataAsset a) => a!=null && a.name==Target+"_SkeletonData";
        static void Restore(IntPtr key)
        {
            if(!cache.Remove(key,out var x))return;
            if(x.Owner!=null){
                x.Owner.atlasAssets=x.Old;
                x.Owner.Clear();
            }
            x.Dispose();
        }
        internal static void Sweep()
        {
            foreach(var entry in cache.ToArray())
                if(entry.Value.Owner==null || !Selected)Restore(entry.Key);
        }
        internal static void Scene(string name){log=name=="GameMain" && Selected;Sweep();}
        static void Sync(SkeletonDataAsset __instance){
            if(__instance!=null && (Selected || cache.Count>0) && TargetAsset(__instance) &&
               cache.ContainsKey(__instance.Pointer)!=Selected)__instance.GetSkeletonData(true);
        }
        static void Prepare(SkeletonDataAsset __instance,out Read __state){
            __state=null;
            if(__instance==null || (!Selected && cache.Count==0))return;
            var key=__instance.Pointer;
            if(!Selected){Restore(key);return;}
            if(!TargetAsset(__instance))return;
            try{
                if(cache.TryGetValue(key,out var x) && x.Owner==null){Restore(key);x=null;}
                if(x!=null && __instance.skeletonData!=null && __instance.atlasAssets?[0]==x.Atlas)return;
                var hash=Hash(__instance.skeletonJSON.bytes);
                if(hash!=Original){
                    MelonLogger.Warning($"[A18] original mismatch {__instance.name} {hash}");
                    Restore(key);return;
                }
                if(x==null){
                    var old=__instance.atlasAssets;
                    var source=old?[0]?.TryCast<SpineAtlasAsset>();
                    if(source==null || old.Length!=1 || source.materials.Length!=1 || source.materials[0]==null)
                        throw new InvalidDataException("Unexpected source atlas");
                    x=new Pages{Owner=__instance,Old=old};
                    try{x.Create(source.materials[0]);}catch{x.Dispose();throw;}
                    cache.Add(key,x);
                }
                var atlas=new Il2CppReferenceArray<AtlasAssetBase>(1);
                atlas[0]=x.Atlas;
                __instance.Clear();
                __instance.atlasAssets=atlas;
                __state=new Read{Parent=pending};pending=__state;
            }catch(Exception e){
                failed=true;Restore(key);MelonLogger.Warning("[A18] restored original: "+e);
            }
        }
        static void Supply(ref Il2CppStructArray<byte> __0){
            if(pending==null || pending.Supplied || __0==null || __0.Length!=1542029 || Hash(__0)!=Original)return;
            __0=new Il2CppStructArray<byte>(Bytes("A18-Cosmic-Solo.skel"));
            pending.Supplied=true;
        }
        static Exception Finish(SkeletonDataAsset __instance,ref SkeletonData __result,Read __state,Exception __exception){
            if(__state==null)return __exception;
            pending=__state.Parent;
            if(__state.Supplied && __exception==null && __result!=null && __result.Bones.Count==137 &&
               __result.Slots.Count==89 && __result.Animations.Count==41 && __result.FindSkin("default")!=null &&
               __result.FindBone("solo_upper_R")!=null && __result.FindBone("solo_nape_mount")!=null){
                MelonLogger.Msg($"[A18] R17 loaded {__instance.name} 137 bones / 89 slots / 41 animations / 2 pages");
                return null;
            }
            failed=true;
            Restore(__instance.Pointer);
            MelonLogger.Warning($"[A18] restored original, supplied={__state.Supplied} {__exception}");
            try{__result=__instance.GetSkeletonData(true);return null;}catch(Exception e){return e;}
        }
        internal static void Report(){
            if(!log || !Selected)return;
            try{
                foreach(var renderer in UObj.FindObjectsOfType<SkeletonAnimation>()){
                    var a=renderer.skeletonDataAsset;
                    if(a==null || !cache.ContainsKey(a.Pointer) || !renderer.isActiveAndEnabled)continue;
                    var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    if(mesh==null || mesh.vertexCount==0)continue;
                    var mats=renderer.GetComponent<MeshRenderer>()?.sharedMaterials;
                    if(mats==null)continue;
                    var names=new List<string>();
                    foreach(var m in mats)names.Add(m?.mainTexture?.name??"null");
                    MelonLogger.Msg($"[A18] renderer={renderer.name} vertices={mesh.vertexCount} textures={string.Join(",",names)}");
                    log=false;break;
                }
            }catch(Exception e){log=false;MelonLogger.Warning("[A18] renderer probe: "+e.Message);}
        }
    }
}
