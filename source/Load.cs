using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OXP3Boost
{
    // One Windows process snapshot for the whole game list. Query paths only
    // for matching names; do not retain information on unrelated processes.
    internal static class GameScan
    {
        [DllImport("kernel32.dll",SetLastError=true)] private static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint id);
        [DllImport("kernel32.dll",ExactSpelling=true,SetLastError=true)] private static extern bool Process32FirstW(IntPtr handle,IntPtr entry);
        [DllImport("kernel32.dll",ExactSpelling=true,SetLastError=true)] private static extern bool Process32NextW(IntPtr handle,IntPtr entry);
        [DllImport("kernel32")] private static extern bool CloseHandle(IntPtr h);
        internal static long Scans;
        internal static volatile ScanFault Fault;
        internal static volatile uint MatchedPid;
        internal static volatile string Matched="";
        internal static Profile? Detect(string[] games,string[] full)
        {
            MatchedPid=0;Matched="";Fault=null;if(games.Length==0)return Profile.Off;
            var names=new HashSet<string>(games.Select(g=>Path.GetFileName(g)),StringComparer.OrdinalIgnoreCase);
            // Do not allocate managed names for entries with an unrelated initial.
            var initials=new HashSet<char>();
            foreach(var name in names)if(name.Length>0)initials.Add(Char.ToUpperInvariant(name[0]));
            IntPtr h=CreateToolhelp32Snapshot(2,0);
            if(h==new IntPtr(-1)){
                Fault=new ScanFault("SNAPSHOT","",0,Marshal.GetLastWin32Error());
                return Profiles.Sample(games,full,Processes.Find);
            }
            System.Threading.Interlocked.Increment(ref Scans);
            IntPtr p=IntPtr.Zero;
            try{
                // x64 PROCESSENTRY32W: dwSize=568, PID at 8, WCHAR szExeFile[260] at 44.
                p=Marshal.AllocHGlobal(568);Marshal.WriteInt32(p,568);
                bool smart=false,unknown=false,unknownFull=false;
                if(!Process32FirstW(h,p)){Fault=new ScanFault("FIRST","",0,Marshal.GetLastWin32Error());return null;}
                do{
                    char first=unchecked((char)Marshal.ReadInt16(p,44));
                    if(first<128 && !initials.Contains(Char.ToUpperInvariant(first)))continue;
                    string name=Marshal.PtrToStringUni(IntPtr.Add(p,44));
                    if(!names.Contains(name))continue;
                    int code;uint pid=unchecked((uint)Marshal.ReadInt32(p,8));
                    var path=Native.Image(pid,out code);
                    if(path==null){
                        if(Fault==null || code==5)Fault=new ScanFault("IMAGE",name,pid,code);
                        unknown=true;
                        if(full.Any(f=>Native.Same(Path.GetFileName(f),name)))unknownFull=true;
                    }else if(games.Contains(path,StringComparer.OrdinalIgnoreCase)){
                        if(full.Contains(path,StringComparer.OrdinalIgnoreCase))return Profile.Full;
                        if(!smart){Matched=path;MatchedPid=pid;}smart=true;
                    }
                }while(Process32NextW(h,p));
                int end=Marshal.GetLastWin32Error();
                if(end!=18){Fault=new ScanFault("NEXT","",0,end);return null;}
                if(unknownFull)return null;
                if(smart)return Profile.Smart;
                return unknown?(Profile?)null:Profile.Off;
            }finally{if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);CloseHandle(h);}
        }
    }

    internal sealed class LoadMeter : IDisposable
    {
        [DllImport("kernel32.dll",ExactSpelling=true)]
        private static extern bool K32GetProcessMemoryInfo(IntPtr process,[Out] byte[] buffer,uint len);
        private readonly Process self=Process.GetCurrentProcess();
        private readonly Stopwatch watch=Stopwatch.StartNew();
        private readonly int cores=Environment.ProcessorCount;
        private readonly byte[] counters=new byte[80];
        private double start,initial,previous,prevCPU;
        private long startScan;
        internal double Average,Peak,Resident,MaxResident,Seconds;
        internal long Scans;
        internal static double Usage(double used,double elapsed,int cpus){
            return elapsed>0 && cpus>0?Math.Max(0,100*used/elapsed/cpus):0;
        }
        internal void Reset(){
            start=previous=watch.Elapsed.TotalSeconds;
            startScan=System.Threading.Interlocked.Read(ref GameScan.Scans);
            initial=prevCPU=self.TotalProcessorTime.TotalSeconds;
            Resident=MaxResident=Seconds=Peak=Average=0;Scans=0;ReadMemory();
        }
        private void ReadMemory(){
            try{
                if(K32GetProcessMemoryInfo(new IntPtr(-1),counters,80)){
                    Resident=BitConverter.ToUInt64(counters,16)/1048576.0;
                    MaxResident=Math.Max(Resident,MaxResident);
                }
            }catch(EntryPointNotFoundException){}
        }
        internal void Update(bool force){
            double now=watch.Elapsed.TotalSeconds;
            if(!force && now-previous<5)return;
            double cpu=self.TotalProcessorTime.TotalSeconds;
            Seconds=now-start;
            Average=Usage(cpu-initial,Seconds,cores);
            if(now-previous>=5)Peak=Math.Max(Peak,Usage(cpu-prevCPU,now-previous,cores));
            previous=now;prevCPU=cpu;
            Scans=System.Threading.Interlocked.Read(ref GameScan.Scans)-startScan;
            ReadMemory();
        }
        internal string Brief(){
            return AppLang.T(67,"앱 CPU 평균 ")+(Seconds>=1?Average.ToString("0.00")+"%":"—")+AppLang.T(68,"  ·  메모리 ")+(Resident>0?Resident.ToString("0.0")+" MiB":"—");
        }
        internal string Summary(){
            return Brief()+AppLang.T(69," · 5초 이상 구간 CPU 최고 ")+(Seconds>=5?Peak.ToString("0.00")+"%":"—")+
                AppLang.T(70," · 최대 관측 메모리 ")+MaxResident.ToString("0.0")+" MiB · "+Seconds.ToString("0.0")+AppLang.T(71,"초 / 감시 스냅샷 ")+Scans+AppLang.T(17,"회");
        }
        public void Dispose(){self.Dispose();}
    }
}
