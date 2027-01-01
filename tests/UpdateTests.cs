using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Reflection;

class UpdateTests {
    static void Assert(bool ok,string name){
        if(!ok)throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    static void Reject(Action act,string name){
        try{act();}catch(InvalidDataException){Console.WriteLine("PASS "+name);return;}
        throw new Exception(name);
    }
    static byte[] Package(bool extra){
        using(var output=new MemoryStream()){
            using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
                foreach(var name in Updates.Files){
                    using(var stream=zip.CreateEntry(name).Open()){
                        if(name.EndsWith(".exe")){
                            using(var input=File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name)))input.CopyTo(stream);
                        }else stream.WriteByte(65);
                    }
                }
                if(extra)zip.CreateEntry("../extra");
            }
            return output.ToArray();
        }
    }
    static string Digest(byte[] data){
        using(var h=SHA256.Create())return "sha256:"+BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
    }
    static int Main(string[] args){try{return Run(args);}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message);return 1;}}
    static int Run(string[] args){
        if(args.Length>0){
            if(args[0]=="fail")return 5;
            if(args[0]=="timeout"){Thread.Sleep(6000);return 5;}
            var id=Updates.Handoff(args);
            if(!Updates.Pending(id))return 2;
            Updates.Confirm(Assembly.GetExecutingAssembly().Location,id);
            Thread.Sleep(250);return 0;
        }
        var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"PS-Test-"+Guid.NewGuid().ToString("N"))).FullName;
        Catalog.Root=root;
        var gate=new NoticeGate();
        gate.Record("v99.0.0",false);
        Assert(!gate.Ready(false,0)&&!gate.Ready(true,1000)&&!gate.Ready(true,60999),"60 second quiet period");
        Assert(!gate.Ready(false,61000)&&!gate.Ready(true,62000)&&!gate.Ready(true,121999)&&gate.Ready(true,122000),"game restarts countdown");
        gate=new NoticeGate();gate.Load();
        Assert(gate.Tag=="v99.0.0"&&!gate.Ready(true,0)&&gate.Ready(true,60000),"pending survives restart");
        gate.Record(gate.Tag,true);
        gate=new NoticeGate();gate.Load();
        Assert(gate.Sent&&!gate.Ready(true,0)&&!gate.Ready(true,86400000),"one notice per version");
        gate.Record("v99.0.1",false);
        Assert(gate.Ready(true,86400001),"new release eligible");
        gate.Record(null,false);
        var transaction=Guid.NewGuid();
        Assert(PrimarySwap.StartHidden(new[]{"--tray"},Guid.Empty),"normal tray launch");
        Assert(!PrimarySwap.StartHidden(new[]{"--tray"},transaction),"legacy update visible");
        foreach(bool visible in new[]{true,false})foreach(bool paused in new[]{true,false}){
            var options=PrimarySwap.RestartMode(visible,paused).Split(' ');
            Assert(PrimarySwap.StartHidden(options,transaction)==!visible&&(Array.IndexOf(options,"--paused")>=0)==paused,"restart visibility and pause "+visible+" "+paused);
        }
        Assert(PrimarySwap.SafeToOffer(false,false,false,false,false),"idle");
        for(int i=0;i<5;i++)Assert(!PrimarySwap.SafeToOffer(i==0,i==1,i==2,i==3,i==4),"busy guard "+i);
        var data=Package(false);
        var tag="v"+Updates.Current;
        var json=new JavaScriptSerializer().Serialize(new {draft=false,prerelease=false,tag_name=tag,assets=new[]{new{name=Updates.PackageName,digest=Digest(data),browser_download_url=Updates.Repo+"/releases/download/"+tag+"/"+Updates.PackageName}}});
        var old=new Version(1,2,2);
        var c=Updates.Select(json,old);
        Assert(c.Version==Updates.Current&&Updates.Select(json,Updates.Current)==null,"new and current release");
        Reject(()=>Updates.Select(json.Replace("false","true"),old),"unpublished release");
        Reject(()=>Updates.Select(json.Replace("github.com","example.invalid"),old),"unexpected download URL");
        Reject(()=>Updates.Select(json.Replace("sha256:",""),old),"missing digest");
        Assert(!Updates.Allowed(new Uri("http://github.com"))&&!Updates.Allowed(new Uri("https://example.invalid"))&&Updates.Allowed(new Uri("https://release-assets.githubusercontent.com")),"redirect policy");
        Assert(UpdatePrefs.Auto&&Updates.Notify(c,false,true,""),"auto enabled");
        UpdatePrefs.SetAuto(false);
        Assert(!UpdatePrefs.Auto&&!Updates.Notify(c,false,false,""),"auto opt out");
        UpdatePrefs.SetAuto(true);UpdatePrefs.Skip(tag);
        Assert(!Updates.Notify(c,false,true,UpdatePrefs.Skipped)&&Updates.Notify(c,true,false,tag),"manual override and skip");
        Reject(()=>Updates.Stage(c,new byte[]{1},root),"bad digest");
        var extra=Package(true);c.Digest=Digest(extra);
        Reject(()=>Updates.Stage(c,extra,root),"unexpected ZIP entry");
        c.Digest=Digest(data);c.Version=new Version(99,0,0);
        Reject(()=>Updates.Stage(c,data,root),"binary version mismatch");
        c.Version=Updates.Current;
        string exe=Path.Combine(root,Updates.Files[0]);
        foreach(string file in Updates.Files)File.WriteAllText(Path.Combine(root,file),"original");
        foreach(var mode in new[]{"fail","timeout","ok"}){
            var dir=Updates.Stage(c,data,root);
            var id=Guid.ParseExact(Path.GetFileName(dir).Substring(".psupdate-".Length),"N");
            bool launched=false;
            try{
                Updates.Install(dir,exe,()=>Updates.StartVerified(exe,id,mode=="timeout"?250:10000,mode));
                launched=true;
            }catch(Exception e)when(e is IOException||e is TimeoutException){
                if(e is Updates.RestoreFailedException||mode=="ok")throw;
            }
            Assert(launched==(mode=="ok"),"handoff "+mode);
            if(!launched){
                Assert(Updates.Files.All(n=>File.ReadAllText(Path.Combine(root,n))=="original"),"restore all files "+mode);
                Updates.Clean(dir);
            }else{
                Assert(File.ReadAllText(Path.Combine(root,"README.txt"))=="A","new files");
                for(int i=0;i<50&&Directory.Exists(dir);i++)Thread.Sleep(100);
                Assert(!Directory.Exists(dir),"backup cleanup");
            }
        }
        foreach(var file in Updates.Files){
            for(int i=0;;i++){
                try{File.Delete(Path.Combine(root,file));break;}
                catch(IOException)when(i<50){Thread.Sleep(100);}
                catch(UnauthorizedAccessException)when(i<50){Thread.Sleep(100);}
            }
        }
        File.Delete(Path.Combine(root,"skip-update.txt"));Directory.Delete(root);
        return 0;
    }
}
