using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;

static class Recovery{
    static string FileName{get{return Path.Combine(Catalog.Root,"pending-v09.txt");}}
    public static string Layout(List<Display> all,Display origin){
        return String.Join("|",all.OrderBy(d=>d.name,StringComparer.Ordinal).Select(d=>String.Join(",",
            d.name,d.m.x-origin.m.x,d.m.y-origin.m.y,d.m.width,d.m.height)));
    }
    public static void Begin(List<Display> all,Display target){
        Directory.CreateDirectory(Catalog.Root);
        if(File.Exists(FileName))throw new IOException(Lang.T("前回の画面設定を確認してください。"));
        File.WriteAllLines(FileName+".tmp",new[]{all.Single(d=>d.main).name,target.name,Layout(all,target)});
        File.Move(FileName+".tmp",FileName);
    }
    public static void Clear(){File.Delete(FileName);}
    public static void Check(Func<List<Display>> read,Action<List<Display>,Display> apply,Func<string,bool> ask){
        if(!File.Exists(FileName))return;
        var data=File.ReadAllLines(FileName);
        if(data.Length!=3||!Catalog.ValidScreen(data[0])||!Catalog.ValidScreen(data[1])||data[0]==data[1]||String.IsNullOrWhiteSpace(data[2])){
            if(Catalog.Quarantine(FileName,ask,true))return;
            throw new OperationCanceledException();
        }
        var now=read();var main=now.Single(d=>d.main);
        if(main.name==data[0]){Clear();return;}
        var previous=now.Find(d=>d.name==data[0]);
        if(previous==null||main.name!=data[1]||Layout(now,main)!=data[2]){
            if(!ask(Lang.T("モニター構成が変わりました。現在の設定を維持して前回の復旧記録を破棄しますか？")))throw new Exception(Lang.T("画面設定を確認してから再起動してください。"));
        }else if(ask(Lang.T("前回の切り替えが完了していません。メインモニターを ")+previous.name.Substring(4)+Lang.T(" に戻しますか？\n「いいえ」で現在の設定を維持し、復旧記録を破棄します。"))){
            now=read();
            if(now.Single(d=>d.main).name!=data[1]||Layout(now,now.Single(d=>d.main))!=data[2])throw new Exception(Lang.T("モニター構成が変わりました。再起動してください。"));
            apply(now,now.Single(d=>d.name==data[0]));
        }
        Clear();
    }
}
