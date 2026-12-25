using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using MelonLoader;
namespace Bubu;
public partial class Main {
    readonly Dictionary<SkinOption,string> loadErrors=new();
    readonly List<(int Role,SkinOption Skin,string Title,string Problem)> library=new();
    string customDir,folderMessage="";
    int libraryPage,validCount,roleCount;
    void BuildLibrary(string root,SkinCatalog catalog){
        customDir=root;
        library.Clear();
        for(int i=0;i<_settings.Length;i++){
            foreach(var item in _settings[i].Character.Skins)
                if(!item.IsPreset)library.Add((i,item,item.Name,null));
        }
        validCount=library.Count;
        roleCount=library.Select(x=>x.Role).Distinct().Count();
        foreach(var failure in catalog.Failures)library.Add((-1,null,failure.Folder,failure.Reason));
        MelonLogger.Msg($"[Bubu] 1.7.2 自定义皮肤 {validCount} 套 / {roleCount} 个角色 / 扫描失败 {catalog.Failures.Count}");
    }
    void DrawLibrary(){
        const int perPage=4;
        int pages=Math.Max(1,(library.Count+perPage-1)/perPage);
        if(Event.current.type==EventType.ScrollWheel){
            libraryPage=Math.Clamp(libraryPage+Math.Sign(Event.current.delta.y),0,pages-1);pressed=-1;
        }
        var mint=C(0x42ffda);
        Box(184,55,912,610,C(0xb95aff));Box(190,61,900,598,dark);
        Pic("panel",190,61,900,74);
        Text(705,71,350,52,$"已识别 {validCount} 套  /  {roleCount} 个角色",21,white,true);
        if(library.Count==0){
            Pic("row",222,161,836,198);
            Text(233,185,814,55,"还没有安装自定义皮肤",30,gold,true);
            Text(233,244,814,40,"可以安装其他玩家分享的作品，也可以用 BuBu 皮肤编辑器制作自己的皮肤。",19,white,true);
            Text(233,293,814,38,"新底模会自动加入左侧列表，同一底模的皮肤会放在一起。",18,muted,true);
        }else{
            for(int i=0;i<perPage;i++){
                int k=libraryPage*perPage+i;if(k>=library.Count)break;
                var item=library[k];float y=146+55*i;
                var row=item.Role<0?null:_settings[item.Role];
                string error=item.Problem;
                if(item.Skin!=null)loadErrors.TryGetValue(item.Skin,out error);
                bool enabled=row!=null && row.Active==item.Skin;
                Box(222,y,836,51,C(i%2==0?0x511585:0x411076));
                Text(235,y,231,51,Short(item.Title,11),19,white);
                Text(471,y,301,51,Short(error??row.Character.Name,17),17,error!=null?gold:muted);
                Text(774,y,117,51,error!=null?"加载失败":enabled?"已启用":"已识别",17,error!=null?gold:enabled?mint:white,true);
                if(row!=null && Btn(908,y+5,136,41,"定位 ›",true)){
                    Choose(item.Role);option=(row.Character.Skins.IndexOf(item.Skin)+1)/2;
                    popup=0;
                    MelonLogger.Msg($"[Bubu] 1.7.2 定位 {row.Character.Id} / {item.Skin.Id} / 第 {option+1} 页");
                    return;
                }
                if(error!=null && R(222,y,680,51).Contains(mouse))Text(226,368,828,39,Short(error,46),16,gold);
            }
            if(pages>1){
                if(Btn(800,405,74,32,"◀"))libraryPage=(libraryPage+pages-1)%pages;
                Text(875,404,108,34,$"{libraryPage+1} / {pages}",17,white,true);
                if(Btn(984,405,74,32,"▶"))libraryPage=(libraryPage+1)%pages;
            }
        }
        Text(224,398,550,42,"安装方法",22,mint);
        Text(224,444,830,33,"1   解压皮肤包，找到直接包含 skin.json 的文件夹。",19,white);
        Text(224,479,830,33,"2   打开皮肤目录，把整个文件夹放入 Custom Skin，避免多套一层目录。",19,white);
        Text(224,514,830,33,"3   重启游戏，在这里定位皮肤，选中外观后点击「应用并保存」。",19,white);
        Text(224,550,832,31,folderMessage.Length>0?folderMessage:"可选展示图 preview.png 与 skin.json 放在同一目录。",16,muted);
        if(Btn(224,591,300,48,"打开皮肤文件夹",true)){
            try{
                Directory.CreateDirectory(customDir);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=customDir,UseShellExecute=true});
                folderMessage="已请求打开皮肤目录，安装后请重启游戏。";
            }catch(Exception ex){
                folderMessage="请手动打开游戏根目录中的 Custom Skin 文件夹。";
                MelonLogger.Warning("[Bubu] 打开目录失败 "+ex.Message);
            }
        }
        if(Btn(838,591,220,48,"返回换肤"))popup=0;
    }
}
