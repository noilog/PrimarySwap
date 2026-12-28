using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using System.Web.Script.Serialization;

static class Updates {
    internal const string PackageName="PrimarySwap-win.zip";
    internal const string Repo="https://github.com/noilog/PrimarySwap";
    internal static readonly Version Current=new Version(typeof(Updates).Assembly.GetName().Version.ToString(3));
    
    public class Asset {
        public string name {get;set;}
        public string browser_download_url {get;set;}
        public string digest {get;set;}
    }
    public class Release {
        public bool draft {get;set;}
        public bool prerelease {get;set;}
        public string tag_name {get;set;}
        public Asset[] assets {get;set;}
    }
    internal sealed class Candidate {
        public Version Version;
        public string Tag,Name,Url,Digest;

    }
    internal static bool Official {
        get {
#if RELEASE_CHANNEL
            return true;
#else
            return false;
#endif
        }
    }
    // Only stable, exact-tag GitHub assets carrying a SHA-256 digest are eligible.
    internal static Candidate Select(string json,Version current){
        var r=new JavaScriptSerializer{MaxJsonLength=4194304}.Deserialize<Release>(json);
        if(r==null||r.draft||r.prerelease||!Regex.IsMatch(r.tag_name??"", @"\Av?[0-9]+\.[0-9]+\.[0-9]+\z")
            ||!Version.TryParse(r.tag_name.TrimStart('v'),out var v))throw new InvalidDataException();
        if(v<=current)return null;
        string url=Repo+"/releases/download/"+r.tag_name+"/"+PackageName;
        var asset=r.assets?.SingleOrDefault(a=>a?.name==PackageName&&a.browser_download_url==url);
        if(!Regex.IsMatch(asset?.digest??"", @"\Asha256:[0-9a-fA-F]{64}\z"))throw new InvalidDataException();
        return new Candidate{Version=v,Tag=r.tag_name,Name=PackageName,Url=url,Digest=asset.digest};
    }
    internal static bool Notify(Candidate c,bool manual,bool auto,string skipped){
        return c!=null&&(manual||(auto&&skipped!=c.Tag));
    }
    internal static bool Allowed(Uri url){
        return url.Scheme=="https"&&url.IsDefaultPort&&url.UserInfo==""&&
            new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(url.Host);
    }
    static byte[] Get(string url,int limit,int redirects=0){
        var uri=new Uri(url);
        if(!Allowed(uri)||redirects>4)throw new InvalidDataException();
        if(ServicePointManager.SecurityProtocol!=SecurityProtocolType.SystemDefault)
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=WebRequest.CreateHttp(uri);
        req.UserAgent="PrimarySwap/"+Current;
        req.Timeout=20000;req.ReadWriteTimeout=20000;req.AllowAutoRedirect=false;
        using(var resp=(HttpWebResponse)req.GetResponse()){
            if((int)resp.StatusCode>=300&&(int)resp.StatusCode<400&&resp.Headers["Location"]!=null){
                var next=new Uri(uri,resp.Headers["Location"]);
                resp.Close();return Get(next.AbsoluteUri,limit,redirects+1);
            }
            if(resp.StatusCode!=HttpStatusCode.OK||resp.ContentLength>limit)throw new InvalidDataException();
            using(var input=resp.GetResponseStream())
            using(var data=new MemoryStream()){
                byte[] block=new byte[32768];
                int n;
                while((n=input.Read(block,0,block.Length))!=0){
                    if(data.Length+n>limit)throw new InvalidDataException();
                    data.Write(block,0,n);
                }
                return data.ToArray();
            }
        }
    }
    public class Repository { public Account owner {get;set;} public string full_name {get;set;} }
    public class Account { public long id {get;set;} }
    internal static Candidate Latest(){
        const string api="https://api.github.com/repos/noilog/PrimarySwap";
        var repo=new JavaScriptSerializer().Deserialize<Repository>(Encoding.UTF8.GetString(Get(api,1048576)));
        if(repo?.owner?.id!=372562362||repo.full_name!="noilog/PrimarySwap")throw new InvalidDataException();
        return Select(Encoding.UTF8.GetString(Get(api+"/releases/latest",4194304)),Current);
    }
    internal static readonly string[] Files={"PrimarySwap.exe","README.txt","利用規約.txt"};
    internal static string Download(Candidate c){
        if(string.IsNullOrEmpty(c.Digest))throw new InvalidDataException();
        return Stage(c,Get(c.Url,33554432),Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath));
    }
    internal static string Stage(Candidate c,byte[] data,string folder){
        using(var hash=SHA256.Create()){
            string actual="sha256:"+BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
            if(!string.Equals(actual,c.Digest,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        }
        var dir=Directory.CreateDirectory(Path.Combine(folder,".psupdate-"+Guid.NewGuid().ToString("N"))).FullName;
        try{
            using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
                if(zip.Entries.Count!=Files.Length)throw new InvalidDataException();
                foreach(var name in Files){
                    var item=zip.GetEntry(name);
                    if(item==null||item.Length<=0||item.Length>16777216)throw new InvalidDataException();
                    using(var input=item.Open())
                    using(var output=new FileStream(Path.Combine(dir,name),FileMode.CreateNew)){
                        var buffer=new byte[32768];int n;
                        while((n=input.Read(buffer,0,buffer.Length))>0){
                            if(output.Length+n>item.Length)throw new InvalidDataException();
                            output.Write(buffer,0,n);
                        }
                        if(output.Length!=item.Length)throw new InvalidDataException();
                    }
                }
            }
            var exe=AssemblyName.GetAssemblyName(Path.Combine(dir,Files[0]));
            if(exe.Name!="PrimarySwap"||exe.Version.ToString(3)!=c.Version.ToString())throw new InvalidDataException();
            return dir;
        }catch{Clean(dir);throw;}
    }
    internal static void Clean(string dir){
        try{foreach(var name in Files)File.Delete(Path.Combine(dir,name));Directory.Delete(dir);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    // Rename the running binary on its own volume. Keep original files until launch succeeds.
    internal static void Install(string dir,string exe,Action launch){
        string home=Path.GetDirectoryName(exe);
        if(!string.Equals(Path.GetFileName(exe),Files[0],StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        var undo=new System.Collections.Generic.Stack<Action>();
        try{
            foreach(string name in Files.Reverse()){
                string src=Path.Combine(dir,name),dst=name==Files[0]?exe:Path.Combine(home,name),bak=src+".previous";
                if(File.Exists(dst)){
                    File.Move(dst,bak);
                    undo.Push(()=>File.Move(bak,dst));
                }
                File.Move(src,dst);
                undo.Push(()=>File.Move(dst,src));
            }
            launch();
        }catch{
            Exception failure=null;
            while(undo.Count>0){
                try{undo.Pop()();}catch(Exception e){failure=e;}
            }
            if(failure!=null)throw new RestoreFailedException(dir,failure);
            throw;
        }
    }
    internal sealed class RestoreFailedException:IOException {
        internal RestoreFailedException(string dir,Exception inner):base(dir,inner){}
    }

    // The old process owns the rollback until the new UI and monitor watcher are ready.
    internal static string Channel(Guid id)=>@"Local\PrimarySwap.Update."+id.ToString("N");
    internal static void StartVerified(string exe,Guid id,int timeout=30000,string mode="--tray"){
        string channel=Channel(id);
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,channel,out bool created))
        using(var commit=new EventWaitHandle(false,EventResetMode.ManualReset,channel+".commit",out bool fresh)){
            if(!created||!fresh)throw new IOException();
            var info=new ProcessStartInfo(exe,mode+" /handoff="+id.ToString("N")){UseShellExecute=false,CreateNoWindow=true};
            using(var child=Process.Start(info)){
                if(child==null)throw new IOException();
                var timer=Stopwatch.StartNew();
                try{
                    while(!ready.WaitOne(100)){
                        if(child.HasExited)throw new IOException("Startup failed");
                        if(timer.ElapsedMilliseconds>=timeout)throw new TimeoutException();
                    }
                    if(child.WaitForExit(1000))throw new IOException("Unexpected exit");
                    commit.Set();
                }catch{
                    if(!child.HasExited){
                        try{child.Kill();}catch(InvalidOperationException){}
                        if(!child.WaitForExit(5000))throw new IOException();
                    }
                    throw;
                }
            }
        }
    }
    internal static Guid Handoff(string[] args){
        string arg=args.FirstOrDefault(x=>x.StartsWith("/handoff=",StringComparison.Ordinal));
        return arg!=null&&Guid.TryParseExact(arg.Substring(9),"N",out var id)?id:Guid.Empty;
    }
    internal static bool Pending(Guid id){
        if(id==Guid.Empty||!EventWaitHandle.TryOpenExisting(Channel(id),out var signal))return false;
        using(signal)return !signal.WaitOne(0);
    }
    internal static void Confirm(string exe,Guid id){
        string channel=Channel(id);
        if(!EventWaitHandle.TryOpenExisting(channel,out var ready))throw new IOException();
        using(ready){
            if(!EventWaitHandle.TryOpenExisting(channel+".commit",out var commit))throw new IOException();
            using(commit){
                ready.Set();
                if(!commit.WaitOne(15000))throw new TimeoutException();
            }
        }
        // Only remove this transaction's backups, once the old executable is unlocked.
        Task.Run(()=>CleanupBackup(exe,id));
    }
    static void CleanupBackup(string exe,Guid id){
        string dir=Path.Combine(Path.GetDirectoryName(exe),".psupdate-"+id.ToString("N"));
        for(int i=0;i<40;i++){
            try{
                if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
                foreach(var name in Files)File.Delete(Path.Combine(dir,name+".previous"));
                Directory.Delete(dir);return;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            Thread.Sleep(250);
        }
    }
}
