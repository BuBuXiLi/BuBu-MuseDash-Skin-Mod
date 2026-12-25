using System;
using System.IO;
using Il2CppInterop.Runtime;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using MelonLoader;
using Object=UnityEngine.Object;

namespace Bubu;
public partial class Main {
    static readonly string[] keys={"neko","bloodheir","thief","sleepy","amiya","el-clear","char_3_magic","char_1_worker"};
    static Color C(int hex)=>new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f);
    static readonly Color white=Color.white,dark=C(0x30094d),gold=C(0xffdf38),purple=C(0x6722aa),pink=C(0xe71372),muted=C(0xe3c5ff);
    readonly Dictionary<string,Texture2D> art=new();
    readonly Dictionary<Texture2D,IntPtr> roots=new();
    readonly List<IntPtr> styleRoots=new();
    void ReleaseUI(Texture2D t){
        if(ReferenceEquals(t,null))return;
        try{Object.Destroy(t);}finally{if(roots.Remove(t,out var h))IL2CPP.il2cpp_gchandle_free(h);}
    }
    readonly HashSet<string> unavailableClips=new(),shownClips=new();
    Texture2D preview;
    string previewKey;
    int index,first,option,mode,popup,pressed=-1,control;
    bool paused,closeAfter,painting,clicked;
    float scale,ox,oy,start,freeze;
    GUIStyle label,center;
    Font font;
    Vector2 mouse;
    static string Short(string s,int max){
        if(string.IsNullOrWhiteSpace(s))return "—";
        s=s.Replace('\r',' ').Replace('\n',' ').Trim();
        return s.Length>max?s.Substring(0,max-1)+"…":s;
    }
    static SkinOption Selected(SkinSettings r)=>r.Edited?r.ResolveDraft():r.Active??r.ResolveDraft();
    static bool On(SkinSettings r)=>r.Edited?r.DraftEnabled && r.ResolveDraft()!=null:r.Active!=null;
    int Dirty()=>_settings.Count(r=>r.Edited);
    void BeginWindow(){
        unavailableClips.Clear();_menuOpen=true;_status="";popup=0;pressed=-1;closeAfter=false;
        ResetRows();
        int id=ActiveIndex();
        if(id<0)id=Array.FindIndex(_settings,x=>x.Character.Id==lastRole.Value);
        first=0;Choose(id<0?0:id);
    }
    void ResetRows(){
        foreach(var r in _settings){
            r.DraftEnabled=r.Enabled.Value;r.DraftSelection=r.Selected.Value??"";r.Edited=false;
        }
    }
    void EndWindow(bool remember){
        _menuOpen=false;holdEntry=opening=closeAfter=_applyQueued=false;popup=0;pressed=-1;
        swallowUntil=remember?Time.frameCount+2:-1;
        if(remember) Remember();
        FreePreview();
        foreach(var k in art.Keys.Where(k=>k!="entry").ToArray()){
            ReleaseUI(art[k]);art.Remove(k);
        }
    }
    void Remember(){
        try{lastRole.Value=_settings[index].Character.Id;_category.SaveToFile(false);}
        catch(Exception e){MelonLogger.Warning("[Bubu] 菜单偏好保存失败 "+e.Message);}
    }
    void AfterApply(){
        if(closeAfter && Dirty()==0)EndWindow(true);
        closeAfter=false;
    }
    void Back(){
        pressed=-1;
        if(popup!=0){popup=0;return;}
        if(Dirty()>0)popup=2;else EndWindow(true);
    }
    void Choose(int k){
        index=k;first=Math.Clamp(first,Math.Max(0,k-7),Math.Min(k,Math.Max(0,_settings.Length-8)));
        var r=_settings[k];var id=r.Character.Skins.IndexOf(Selected(r));
        option=id<0?0:(id+1)/2;Play(0);
    }
    void Play(int m){mode=m;paused=false;start=Time.realtimeSinceStartup;FreePreview();}
    void EditAt(int k,SkinOption skin){
        var r=_settings[k];var prev=Selected(r);
        r.DraftEnabled=skin!=null;r.DraftSelection=(skin??prev)?.Id??r.DraftSelection;
        r.Edited=r.DraftEnabled!=(r.Active!=null) || (skin!=null && r.Active!=skin);
        if(!r.Edited){r.DraftSelection=r.Selected.Value??"";r.DraftEnabled=r.Enabled.Value;}
        _status="";Choose(k);
    }
    void FreePreview(){ReleaseUI(preview);preview=null;previewKey=null;}
    Texture2D Load(string key,bool file=false){
        Texture2D t=null;
        try{
            using Stream st=file?File.OpenRead(key):typeof(Main).Assembly.GetManifestResourceStream("Bubu.UI."+key+".png");
            if(st==null||st.Length<24||st.Length>8388608)throw new InvalidDataException("PNG 大小异常");
            var data=new byte[(int)st.Length];int off=0;
            while(off<data.Length){int n=st.Read(data,off,data.Length-off);if(n<=0)throw new EndOfStreamException();off+=n;}
            if(file){
                uint U(int p)=>System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(p,4));
                if(U(0)!=0x89504e47||U(4)!=0x0d0a1a0a||U(12)!=0x49484452||U(16) is 0 or >2048||U(20) is 0 or >2048)
                    throw new InvalidDataException("预览须为不超过 2048² 的 PNG");
            }
            t=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(t,data,true))throw new InvalidDataException("PNG 无法解码");
            t.name="__bubu_ui";t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            t.hideFlags=HideFlags.DontUnloadUnusedAsset;roots.Add(t,IL2CPP.il2cpp_gchandle_new(t.Pointer,false));return t;
        }catch(Exception e){if(t!=null)Object.Destroy(t);MelonLogger.Warning("[Bubu] 预览 "+key+" "+e.Message);return null;}
    }
    Texture2D Art(string key){
        if(!art.TryGetValue(key,out var t))art[key]=t=Load(key);
        return t;
    }
    Rect R(float x,float y,float w,float h)=>new Rect(ox+x*scale,oy+y*scale,w*scale,h*scale);
    void Fill(Rect rect,Color c){
        if(!painting)return;var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
    }
    void Box(float x,float y,float w,float h,Color c)=>Fill(R(x,y,w,h),c);
    void Pic(string key,float x,float y,float w,float h){
        if(!painting)return;var t=Art(key);if(t!=null)GUI.DrawTexture(R(x,y,w,h),t);
    }
    void Text(float x,float y,float w,float h,string str,int size,Color c,bool mid=false){
        if(!painting)return;
        var g=mid?center:label;g.fontSize=Mathf.RoundToInt(size*scale);g.normal.textColor=c;
        GUI.Label(R(x,y,w,h),str,g);
    }
    bool Hit(float x,float y,float w,float h){
        int id=++control;
        if(clicked||_applyQueued||!R(x,y,w,h).Contains(mouse))return false;
        var e=Event.current;
        if(e.button!=0)return false;
        if(e.type==EventType.MouseDown)pressed=id;
        if(e.type==EventType.MouseUp && pressed==id){pressed=-1;return clicked=true;}
        return false;
    }
    bool Btn(float x,float y,float w,float h,string name,bool active=false){
        bool over=R(x,y,w,h).Contains(mouse);
        Box(x,y,w,h,active?gold:over?C(0x9640da):purple);
        Text(x,y,w,h,name,19,active?dark:white,true);return Hit(x,y,w,h);
    }
    public override void OnGUI(){
        if(!_menuAllowed||!guarded||_settings==null)return;
        var e=Event.current;var kind=e.type;
        if(kind==EventType.Layout)return;
        painting=kind==EventType.Repaint;mouse=e.mousePosition;clicked=false;control=0;
        int depth=GUI.depth;var color=GUI.color;
        try{
            GUI.depth=-9000;GUI.color=white;
            if(!_menuOpen){
                var entry=Entry();
                if(painting && Art("entry")!=null)GUI.DrawTexture(entry,Art("entry"));
                if(kind==EventType.MouseDown && e.button==0 && entry.Contains(mouse) && Time.frameCount>swallowUntil){holdEntry=true;pressed=0;e.Use();}
                else if(kind==EventType.MouseUp && e.button==0 && pressed==0){
                    pressed=-1;opening=entry.Contains(mouse);swallowUntil=Time.frameCount+2;e.Use();
                }
                return;
            }
            if(label==null){
                try{font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",24);}catch{}
                label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,richText=false,fontStyle=FontStyle.Bold};
                if(font!=null)label.font=font;
                center=new GUIStyle(label){alignment=TextAnchor.MiddleCenter};
                styleRoots.Add(IL2CPP.il2cpp_gchandle_new(label.Pointer,false));
                styleRoots.Add(IL2CPP.il2cpp_gchandle_new(center.Pointer,false));
                if(font!=null)styleRoots.Add(IL2CPP.il2cpp_gchandle_new(font.Pointer,false));
            }
            float fit=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            scale=fit*Mathf.Clamp(.78f/Mathf.Max(.001f,fit),.64f,.74f)*(smallMode.Value?.84f:1);
            ox=Screen.width*.5f-640*scale;oy=Screen.height*.5f-360*scale;
            if(kind==EventType.KeyDown&&e.keyCode==KeyCode.Escape){if(!_applyQueued)Back();return;}
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.055f,0,.14f,.62f));
            Pic("shell",-12,-12,1304,754);
            Pic("title",368,0,544,75);
            Pic("custom",188,6,170,40);
            if(popup!=0){Dialog();return;}
            if(Hit(188,6,170,40)){popup=3;libraryPage=0;folderMessage="";return;}
            if(Hit(0,0,164,56)){Back();return;}
            if(Hit(1088,0,192,56)){popup=1;return;}
            if(Btn(966,6,110,40,smallMode.Value?"◇ 中窗":"◇ 小窗")){smallMode.Value=!smallMode.Value;return;}
            if(kind==EventType.ScrollWheel){
                int dir=Math.Sign(e.delta.y);pressed=-1;
                if(R(32,80,440,565).Contains(mouse)) first=Math.Clamp(first+dir,0,Math.Max(0,_settings.Length-8));
                if(R(498,80,750,560).Contains(mouse)) option=Math.Clamp(option+dir,0,_settings[index].Character.Skins.Count/2);
            }
            DrawRows();DrawPane();Footer();
        }catch(Exception ex){
            MelonLogger.Warning("[Bubu] 窗口异常，已恢复游戏输入 "+ex);if(_menuOpen){EndWindow(false);swallowUntil=Time.frameCount+2;}else guarded=false;
        }finally{
            GUI.color=color;GUI.depth=depth;
            if(kind==EventType.MouseUp)pressed=-1;
            if((_menuOpen||clicked||Time.frameCount<=swallowUntil)&&e.type!=EventType.Used&&(e.isMouse||e.isKey||kind==EventType.ScrollWheel))e.Use();
        }
    }
    void DrawRows(){
        bool paging=_settings.Length>8;
        float dy=paging?61:65.875f;
        for(int n=0;n<8&&n+first<_settings.Length;n++){
            int k=n+first;var r=_settings[k];var ch=r.Character;
            float y=97+n*dy;bool active=index==k;
            var skin=Selected(r);bool on=On(r);
            bool hover=R(48,y,408,dy-5).Contains(mouse);
            Pic(active?"selected":"row",48,y,408,dy-5);
            if(hover)Box(52,y+4,400,dy-13,new Color(1,1,1,.1f));
            int id=Array.IndexOf(keys,ch.Id);
            if(on && skin?.IsPreset==true && id>=0) Pic("head"+id,52,y+4,95,dy-13);
            else {
                Box(54,y+5,90,dy-15,dark);
                Text(54,y+5,90,dy-15,on?"自定义":"原版",17,muted,true);
            }
            Text(154,y+2,212,29,Short(ch.Name,11),ch.Name.Length>9?17:21,white);
            Text(154,y+28,215,dy-34,(r.Edited?"◆ ":"")+(on?Short(skin?.Name,12):"原版"),17,r.Edited?gold:muted);
            float sy=y+dy*.5f-19;
            Pic(on?"on":"off",367,sy,77,34);
            
            if(Hit(48,y,311,dy-5))Choose(k);
            if(Hit(361,y,94,dy-5)){
                if(on)EditAt(k,null);
                else if(skin!=null)EditAt(k,skin);
                else{Choose(k);_status="请在右侧选择皮肤";}
            }
        }
        if(paging){
            if(Btn(48,586,90,35,"▲"))first=Math.Max(0,first-8);
            Text(142,586,220,35,$"{first+1} – {first+8} / {_settings.Length}",18,white,true);
            if(Btn(364,586,92,35,"▼"))first=Math.Min(_settings.Length-8,first+8);
        }
    }
    bool MotionButton(int x,int width,string title,bool selected){Pic(selected?"chosen":"pill",x,440,width,40);Text(x,440,width,40,title,18,selected?dark:white,true);return Hit(x,440,width,40);} void DrawPane(){
        var r=_settings[index];var ch=r.Character;var skin=On(r)?Selected(r):null;
        int id=skin?.IsPreset==true?Array.IndexOf(keys,ch.Id):-1;
        Pic(id>=0?"card"+id:"neutral",510,97,722,403);
        if(id>=0){
            var group=Clips[id];mode=Math.Clamp(mode,0,group.Length-1);var cl=group[mode];
            if(painting){
                string key="anim"+id+"_"+mode;
                bool drawn=false;
                if(!unavailableClips.Contains(key)){
                    try{
                        if(previewKey!=key){FreePreview();previewKey=key;preview=Load(key);}
                        if(preview!=null){
                            float dt=paused?freeze:Time.realtimeSinceStartup-start;
                            int frame=(int)(Math.Max(0,dt)/cl.Seconds)%cl.Frames;
                            int rows=(cl.Frames+cl.Columns-1)/cl.Columns;
                            var box=R(835,119,359,359);
                            float edge=Mathf.Round(box.width);
                            GUI.BeginGroup(new Rect(Mathf.Round(box.x),Mathf.Round(box.y),edge,edge));
                            try{
                                GUI.DrawTexture(new Rect(-(frame%cl.Columns)*edge,-(frame/cl.Columns)*edge,
                                    cl.Columns*edge,rows*edge),preview);
                            }finally{GUI.EndGroup();}
                            drawn=true;
                            if(shownClips.Add(key))MelonLogger.Msg("[Bubu] 1.7.2 预览首帧已提交 "+key);
                        }else unavailableClips.Add(key);
                    }catch(Exception err){
                        unavailableClips.Add(key);
                        MelonLogger.Warning("[Bubu] 1.7.2 单项预览降级 "+key+" "+err);
                    }
                }
                if(!drawn)Pic("head"+id,877,215,259,150);
            }
            for(int j=0;j<group.Length;j++)
                if(MotionButton(527+j*83,81,group[j].Name,j==mode))Play(j);
            if(MotionButton(527+group.Length*83,52,paused?"▶":"Ⅱ",false)){
                if(paused) start=Time.realtimeSinceStartup-freeze;else freeze=Time.realtimeSinceStartup-start;
                paused=!paused;
            }
        }else{
            Text(537,160,288,40,skin==null?"游戏默认":"◆ 自定义皮肤",22,gold);
            Text(537,205,291,74,Short(skin?.Name??"原版",13),skin==null?48:23,white);
            Box(537,302,246,45,dark);Text(543,302,234,45,Short(ch.Name,12),19,white);
            if(painting){
                if(skin!=null && previewKey==null){
                    var source=skin.Textures.FirstOrDefault()?.FilePath;
                    previewKey=source==null?"":Path.Combine(Path.GetDirectoryName(source),"preview.png");
                    if(File.Exists(previewKey))preview=Load(previewKey,true);
                }
                if(skin!=null && preview!=null)GUI.DrawTexture(R(856,144,316,311),preview,ScaleMode.ScaleToFit);
                else{
                    Text(854,233,314,74,skin==null?"游戏默认外观":"自定义外观",31,dark,true);
                    Text(854,307,314,44,skin==null?"": "未提供可用的预览图",18,dark,true);
                }
            }
        }
        int pages=ch.Skins.Count/2+1;option=Math.Clamp(option,0,pages-1);
        Text(516,504,365,42,"已保存 · "+Short(r.Active?.Name??"原版",14),18,muted);
        if(pages>1){
            if(Btn(927,506,78,35,"◀"))option=(option+pages-1)%pages;
            Text(1008,506,136,35,$"{option+1} / {pages}",18,white,true);
            if(Btn(1146,506,84,35,"▶"))option=(option+1)%pages;
        }else Text(1000,503,226,42,r.Edited?"◆ 待应用":"选择外观",18,r.Edited?gold:white,true);
        for(int n=0;n<2;n++){
            int j=option*2+n;if(j>ch.Skins.Count)break;
            var pick=j==0?null:ch.Skins[j-1];bool chosen=pick==skin;
            float x=510+366*n;bool over=R(x,550,356,72).Contains(mouse);
            Pic(chosen?"picked":"choice",x,550,356,72);
            if(over)Box(x+4,554,348,64,new Color(1,1,1,.09f));
            Text(x+16,554,295,34,Short(pick?.Name??"原版",15),21,white);
            Text(x+16,586,324,30,pick==null?"关闭换肤，保留上次选择":pick.IsPreset?(index>=5 || ch.Id=="amiya"?"内置预设 · 战斗小人":"内置预设"):"自定义 · "+Short(pick.Id,20),16,muted);
            if(chosen)Text(x+301,561,48,46,"✓",30,gold,true);
            if(Hit(x,550,356,72))EditAt(index,pick);
        }
    }
    void Footer(){
        int n=Dirty();var change=n>0;
        Text(43,662,432,53,_status!=""?_status:change?$"◆ {n} 个角色待应用":$"已开启换肤   {_settings.Count(On)} / {_settings.Length}",20,change?gold:white);
        Pic(change?"accept":"saved",475,643,330,77);
        Text(485,649,310,71,_applyQueued?"保存中…":change?$"应用并保存 ({n})":"✓ 已保存",24,change?C(0x185944):muted,true);
        if(Hit(485,649,310,71)&&change)_applyQueued=true;
        if(change){if(Btn(1060,666,171,43,"撤销更改")){ResetRows();Choose(index);_status="已撤销更改";}}
        else Text(1060,666,171,43,"撤销更改",19,muted,true);
    }
    void Dialog(){
        Box(0,0,1280,720,new Color(.06f,0,.16f,.78f));
        if(popup==3){DrawLibrary();return;}
        if(popup==1){
            Box(165,34,950,652,purple);Box(173,42,934,636,dark);
            Text(208,52,860,54,"BuBu   /   Muse Dash Custom Skins   1.7.2",29,gold);
            string[] lines={
            "关于 BuBu",
            "BuBu 是由布布西里独立开发的《喵斯快跑》非官方角色换肤 Mod。",
            "因为非常喜欢这款游戏，希望能为大家带来更多有趣的角色与不同的视觉体验，",
            "所以制作了这个项目。我会在自己有限的时间和精力下持续更新，也希望有更多",
            "喜欢《喵斯快跑》的小伙伴能够参与进来，一起制作和分享自己喜欢的角色。",
            "免费发布",
            "本 Mod 完全免费，作者从未对下载及使用收取费用。",
            "如果你遇到了付费下载或其他收费渠道，请勿付款。",
            "皮肤与素材说明",
            "支持内置作者预设及玩家自定义皮肤。部分皮肤采用贴图修改与重新绘制的方式",
            "制作，部分皮肤包含自定义骨骼、网格及动画调整。原游戏、角色形象及第三方",
            "素材的相关权利归各自权利人所有。本作品为非官方同人创作，仅供学习与交流，",
            "请勿用于商业用途。部分美术素材包含 AI 辅助生成内容。",
            "制作与感谢",
            "程序开发、皮肤制作与维护　布布西里（BuBuXiLi）",
            "重音 Teto 皮肤　原图集创作者 Akrswoop　补全与完善 布布西里",
            "欢迎一起创作",
            "如果你也有喜欢的角色，或者希望尝试制作属于自己的皮肤，欢迎参与交流。",
            "我也愿意与大家分享制作过程中使用的工具和积累的经验。希望你们喜欢～ (❁´◡❁)"};
            for(int j=0;j<lines.Length;j++) Text(208,109+j*26,873,26,lines[j],18,lines[j].Length<=10?gold:white);
            if(Btn(532,615,216,46,"返回换肤",true))popup=0;
        }else{
            Box(260,125,760,470,purple);Box(267,132,746,456,dark);
            Text(315,157,655,48,$"还有 {Dirty()} 个角色未保存",28,gold);
            int j=0;foreach(var row in _settings.Where(a=>a.Edited).Take(8))
                Text(315,211+35*j++,659,35,Short(row.Character.Name,11)+"    "+Short(row.Active?.Name??"原版",10)+" → "+Short(On(row)?Selected(row)?.Name:"原版",10),18,white);
            if(Btn(309,513,195,50,"继续编辑"))popup=0;
            if(Btn(539,513,195,50,"放弃修改")){ResetRows();EndWindow(true);}
            if(Btn(769,513,195,50,"保存并关闭",true)){popup=0;_applyQueued=closeAfter=true;}
        }
    }
}
