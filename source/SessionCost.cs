using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace OXP3Boost
{
    // All counters are cumulative within one scope. Memory is time weighted.
    // CPU max is the largest interval average (intervals of at least 0.5s).
    internal sealed class CostTotals
    {
        internal double Sec,App,Peak,Mem,MaxMb,Covered,PeakDt;
        internal int Samples,Peaks;
        internal void Add(double dt,double a,double ma,int cores){
            if(dt<=0)return;
            Sec+=dt;App+=a;Samples++;
            if(dt>=.5){
                double use=LoadMeter.Usage(a,dt,cores);
                if(use>Peak || Peaks==0){Peak=use;PeakDt=dt;}Peaks++;
            }
            if(ma>0){Mem+=ma*dt;MaxMb=Math.Max(MaxMb,ma);Covered+=dt;}
        }
        internal double AverageMb {get{return Covered>0?Mem/Covered:0;}}
        internal double Cpu(int cores){return LoadMeter.Usage(App,Sec,cores);}
        internal string Line(int cores){
            return String.Format(CultureInfo.InvariantCulture,"APP {0:F3}% / {1:F1} MiB   ·   PEAK {2:F3}% / {3:F1} MiB   ·   {4:F0}s",
                Cpu(cores),AverageMb,Peak,MaxMb,Sec);
        }
        internal string Row(int cores){
            return String.Format(CultureInfo.InvariantCulture,"{0:F2},{1},{2},{3:F4},{4:F4},{5:F4},{6:F1},{7:F1},{8:F2},{9},{10:F3}",
                Sec,Samples,cores,App,Cpu(cores),Peak,AverageMb,MaxMb,Covered,Peaks,PeakDt);
        }
    }
    internal static class UsageLog
    {
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h,out long created,out long ended,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(IntPtr h,[Out]byte[] b,int size);
        static readonly object gate=new object();
        static readonly byte[] counters=new byte[80];
        static readonly Stopwatch timer=Stopwatch.StartNew();
        static readonly int cores=Math.Max(Environment.ProcessorCount,1);
        static readonly CostTotals total=new CostTotals(),idle=new CostTotals(),playing=new CostTotals();
        static readonly string run=Guid.NewGuid().ToString("N").Substring(0,12);
        static readonly IntPtr self=new IntPtr(-1);
        static CostTotals game;
        static string title="",mode="";
        static int index;
        static double a0,last,lastWrite;
        static bool started;
        internal static volatile string Last="",Key="";
        internal static string Run {get{return run;}}
        static double Used(IntPtr handle,double old){
            long c,e,k,u;
            return GetProcessTimes(handle,out c,out e,out k,out u)?(k+u)*1e-7:old;
        }
        static double Memory(IntPtr h){
            return K32GetProcessMemoryInfo(h,counters,80)?BitConverter.ToUInt64(counters,16)/1048576.0:-1;
        }
        internal static void Start(){
            lock(gate)try{
                a0=Used(self,0);timer.Restart();started=true;
                Log("START","TOTAL",total);
            }catch{}
        }
        internal static void Enter(string file,string profile){
            lock(gate)try{
                Sample(true);
                game=new CostTotals();Last="";
                title=Path.GetFileName(file).Replace(',','_').Replace('"','_').Replace('\r','_').Replace('\n','_');
                if(title.Length>0 && !Char.IsLetterOrDigit(title[0]))title="_"+title;
                mode=profile;Key=(++index).ToString(CultureInfo.InvariantCulture);
                Log("BEGIN","SESSION",game);
            }catch{}
        }
        internal static void Leave(){
            lock(gate)try{
                if(game==null)return;
                Sample(true);Last=game.Line(cores);Log("END","SESSION",game);
            }catch{}finally{game=null;title=mode=Key="";}
        }
        internal static void Poll(){
            lock(gate)try{if(started)Sample(false);}catch{}
        }
        internal static void Finish(){
            lock(gate)try{
                if(!started)return;
                if(game!=null)Leave();
                Sample(true);WriteSummary("EXIT");started=false;
            }catch{}
        }
        static void Sample(bool force){
            double t=timer.Elapsed.TotalSeconds,dt=t-last;
            if(dt<=0 || (!force && dt<(game==null?5:.70)))return;
            double a=Used(self,a0),ma=Memory(self),da=Math.Max(0,a-a0);
            total.Add(dt,da,ma,cores);
            if(game==null)idle.Add(dt,da,ma,cores);
            else{
                playing.Add(dt,da,ma,cores);
                game.Add(dt,da,ma,cores);if(dt>=.5)Last=game.Line(cores);
            }
            a0=a;last=t;
            if(t-lastWrite>=60){WriteSummary("POLL");lastWrite=t;}
        }
        static void WriteSummary(string action){
            Log(action,"TOTAL",total);
            if(idle.Samples>0)Log(action,"IDLE",idle);
            if(playing.Samples>0)Log(action,"GAME",playing);
            if(game!=null)Log(action,"SESSION",game);

        }
        static void Log(string action,string scope,CostTotals data){
            string file=Path.Combine(Paths.DirectoryPath,"resources.csv");
            bool specific=scope=="SESSION";
            try{
                if(File.Exists(file) && new FileInfo(file).Length>1500000){
                    if(File.Exists(file+".old"))File.Delete(file+".old");
                    File.Move(file,file+".old");
                }
                string header=File.Exists(file)?"":"Version,Run,LocalTime,Event,Scope,Session,GameExe,Mode,Seconds,Samples,LogicalCPUs,AppCPUSeconds,AppAvgCPUPercent,PeakIntervalCPUPercent,AppAvgMiB,MaxObservedMiB,MemoryCoveredSec,PeakIntervals,PeakIntervalSeconds\r\n";
                File.AppendAllText(file,header+"0.7.0,"+run+","+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture)+","+
                    action+","+scope+","+(specific?Key:"")+","+(specific?title:"")+","+(specific?mode:"")+","+data.Row(cores)+"\r\n",Encoding.UTF8);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    internal static class LocalReport
    {
        internal static string Create(string source){
            if(!File.Exists(Path.Combine(source,"resources.csv")))throw new IOException("No resources.csv. Run OXP3Boost.exe first.");
            string path=Path.Combine(source,"OXP3-v0.7.0-Report-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+".zip");
            string pending=path+".part";
            try{
                using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write))
                using(var zip=new ZipArchive(output,ZipArchiveMode.Create)){

                    foreach(var name in new[]{"resources.csv","resources.csv.old","boost.csv","boost.csv.old"}){
                        string file=Path.Combine(source,name);
                        if(!File.Exists(file))continue;
                        using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                        using(var data=zip.CreateEntry(name,CompressionLevel.Fastest).Open())input.CopyTo(data);
                    }
                }
                File.Move(pending,path);
                return path;
            }catch{try{File.Delete(pending);}catch{}throw;}
        }
    }
}
