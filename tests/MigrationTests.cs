using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

class MigrationTests {
    static void Check(bool ok,string message){
        if(!ok)throw new Exception(message);
        Console.WriteLine("PASS "+message);
    }
    [STAThread] static void Main(){
        var dir=Directory.CreateDirectory(Path.GetFullPath("fixture-"+Guid.NewGuid().ToString("N"))).FullName;
        string old=Path.Combine(dir,"ScreenLaunch"),root=Path.Combine(dir,"PrimarySwap");
        Catalog.Root=old;
        Catalog.Save(new List<Game>{new Game{Name="ゲームA",FileName=@"C:\Games\Test.exe",Target=@"\\.\DISPLAY2",Seconds=20}});
        File.Move(Path.Combine(old,"games.xml"),Path.Combine(old,"games-v09.xml"));
        Lang.Save(true); Skin.Save(3); UpdatePrefs.SetAuto(false); UpdatePrefs.Skip("v1.4.0");
        RemovalDialog.SetDisabled(true);
        var log=new ActivityLog(old);log.Add("ゲームA");log.Flush();
        File.WriteAllText(Path.Combine(old,"pending-v09.txt"),"restore");
        File.WriteAllText(Path.Combine(old,"other.tmp"),"ignore");
        Catalog.Root=root;
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root,"theme.txt"));
        bool failed=false;
        try{PrimarySwap.ImportSettings(old,root);}catch(IOException){failed=true;}
        Check(failed&&!File.Exists(Path.Combine(root,".migration-v131")),"interrupted import");
        Directory.Delete(Path.Combine(root,"theme.txt"));
        PrimarySwap.ImportSettings(old,root);
        Lang.English=false;Skin.Set(0);Lang.Load();Skin.Load();
        var game=Catalog.Load().Single();
        Check(game.Name=="ゲームA"&&game.FileName==@"C:\Games\Test.exe"&&game.Target==@"\\.\DISPLAY2"&&game.Seconds==20,"registration");
        Check(Lang.English&&Skin.Index==3&&RemovalDialog.Disabled&&!UpdatePrefs.Auto&&UpdatePrefs.Skipped=="v1.4.0","preferences");
        Check(new ActivityLog(root).Report()==log.Report()&&File.ReadAllText(Path.Combine(root,"pending-v09.txt"))=="restore","history and recovery");
        Check(File.Exists(Path.Combine(old,"games-v09.xml"))&&!File.Exists(Path.Combine(root,"other.tmp")),"backup retained");
        UpdatePrefs.SetAuto(true);RemovalDialog.SetDisabled(false);Recovery.Clear();Catalog.Save(new List<Game>());
        PrimarySwap.ImportSettings(old,root);
        Check(UpdatePrefs.Auto&&!RemovalDialog.Disabled&&!File.Exists(Path.Combine(root,"pending-v09.txt"))&&Catalog.Load().Count==0,"restart after changes");
        var clean=Path.Combine(dir,"clean");
        PrimarySwap.ImportSettings(Path.Combine(dir,"absent"),clean);
        Check(!File.Exists(Path.Combine(clean,"games.xml")),"clean install");
        var mixed=Directory.CreateDirectory(Path.Combine(dir,"existing")).FullName;
        File.WriteAllText(Path.Combine(mixed,"theme.txt"),"4");
        PrimarySwap.ImportSettings(old,mixed);
        Check(File.ReadAllText(Path.Combine(mixed,"theme.txt"))=="4" && File.Exists(Path.Combine(mixed,"games.xml")),"existing settings preferred");
        string shortcut=Path.Combine(dir,"ScreenLaunch-Watch.lnk"),next=Path.Combine(dir,"PrimarySwap.lnk");
        string exe=Path.Combine(dir,"PrimarySwap.exe");
        PrimarySwap.ImportStartup(dir,exe);
        Check(!File.Exists(next),"startup stays off");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(shortcut);
        link.TargetPath=Path.Combine(dir,"Other.exe");link.Arguments="--tray";link.Save();
        PrimarySwap.ImportStartup(dir,exe);
        Check(File.Exists(shortcut)&&!File.Exists(next),"foreign shortcut preserved");
        link.TargetPath=Path.Combine(dir,@"old\PrimarySwap.exe");link.Save();
        File.Copy(shortcut,next);
        failed=false;
        try{PrimarySwap.ImportStartup(dir,exe);}catch(IOException){failed=true;}
        Check(failed&&File.Exists(shortcut),"shortcut collision");
        File.Delete(next);
        PrimarySwap.ImportStartup(dir,exe);PrimarySwap.ImportStartup(dir,exe);
        dynamic migrated=shell.CreateShortcut(next);
        Check(!File.Exists(shortcut)&&Catalog.Same(migrated.TargetPath,exe)&&migrated.Arguments=="--tray","startup migration");
    }
}
