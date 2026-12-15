using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace OXP3Boost
{
    // Read only optional sensor data from already-running monitoring apps.
    // No driver, injection, installation, or changes to the producer configuration.
    internal sealed class GameMetrics
    {
        internal double? Temp;

        internal long Poll;
        internal bool Recent=true;

        internal string Status=AppLang.T(199,"HWiNFO 공유 꺼짐");
        private static bool Range(long size,long offset,long stride,long count,int min)
        {
            return offset>=44 && stride>=min && stride<=16384 && count>0 && count<=16384 &&
                offset+stride*count<=size;
        }
        private static string Name(MemoryMappedViewAccessor a,long at,int length)
        {
            var buf=new byte[length];
            a.ReadArray(at,buf,0,length);
            int end=Array.IndexOf(buf,(byte)0);
            return Encoding.ASCII.GetString(buf,0,end<0?length:end).Trim();
        }
        internal string Layout="";
        private static char Unit(MemoryMappedViewAccessor a,long pos,long stride)
        {
            // The ANSI degree sign is code-page dependent. Prefer the UTF-8 copy in v2.
            string u="";
            if(stride>=460){
                var b=new byte[16];a.ReadArray(pos+444,b,0,16);
                u=Encoding.UTF8.GetString(b).TrimEnd((char)0).Split((char)0)[0].Trim();
                if(u=="℃" || u=="°C" || u=="C")return 'C';
                if(u=="℉" || u=="°F" || u=="F")return 'F';
            }
            u=Name(a,pos+268,16).ToUpperInvariant();
            if(u=="C" || u=="?C" || u=="??C")return 'C';
            if(u=="F" || u=="?F" || u=="??F")return 'F';
            return '?';
        }
        internal static GameMetrics Hwi(MemoryMappedViewAccessor a,long now)
        {
            var r=new GameMetrics{Status=AppLang.T(200,"HWiNFO 헤더 짧음")};
            if(a.Capacity<44){r.Layout=a.Capacity+" B";return r;}
            // Bytes 48 57 69 53 ('HWiS') are DWORD 0x53695748 on Windows.
            // Keep compatibility with the reversed signature from the earlier parser.
            uint sig=a.ReadUInt32(0),version=a.ReadUInt32(4),revision=a.ReadUInt32(8);
            long poll=a.ReadInt64(12);
            long so=a.ReadUInt32(20),ss=a.ReadUInt32(24),sc=a.ReadUInt32(28);
            long ro=a.ReadUInt32(32),rs=a.ReadUInt32(36),rc=a.ReadUInt32(40);
            r.Layout="SM2 "+sig.ToString("X8")+" v"+version+"."+revision+" · S "+so+"/"+ss+"×"+sc+" · R "+ro+"/"+rs+"×"+rc;
            if(sig==0x44414544 || sig==0x44454144){r.Status=AppLang.T(201,"HWiNFO 센서 종료");return r;}
            if(sig!=0x53695748 && sig!=0x48576953){r.Status=AppLang.T(202,"HWiNFO 서명 불일치");return r;}
            if(version==0){r.Status=AppLang.T(203,"HWiNFO 초기화 대기");return r;}
            if(sc==0 || rc==0){r.Status=AppLang.T(204,"HWiNFO 표본 대기");return r;}
            // Validate the common packed prefix and variable array strides, including extensions.
            if(!Range(a.Capacity,so,ss,sc,264) || !Range(a.Capacity,ro,rs,rc,316) || so+ss*sc>ro){
                r.Status=AppLang.T(205,"HWiNFO 배열 범위 오류");r.Layout+=" · "+a.Capacity+" B";return r;
            }
            if(poll<now-7 || poll>now+2){r.Status=AppLang.T(206,"온도 갱신 지연");r.Layout+=" · poll "+poll+" / now "+now;return r;}
            r.Status=AppLang.T(207,"CPU Package 없음");
            double best=0;
            for(int i=0;i<rc;i++){
                long pos=ro+rs*i;
                if((a.ReadByte(pos+12)|32)!=99)continue;
                if(a.ReadUInt32(pos)!=1)continue;
                uint sensor=a.ReadUInt32(pos+4);
                if(sensor>=sc || !Name(a,pos+12,128).Equals("CPU Package",StringComparison.OrdinalIgnoreCase))continue;
                if(!Name(a,so+ss*sensor+8,128).StartsWith("CPU",StringComparison.OrdinalIgnoreCase))continue;
                char unit=Unit(a,pos,rs);
                double value=a.ReadDouble(pos+284);
                if(unit=='F')value=(value-32)*5/9;
                else if(unit!='C'){r.Status=AppLang.T(208,"CPU 온도 단위 미확인");continue;}
                if(!(value>=5 && value<=115)){r.Status=AppLang.T(209,"CPU 온도 범위 오류");continue;}
                if(value>best)best=value;
            }
            if(poll!=a.ReadInt64(12) || a.ReadUInt32(0)!=sig || version!=a.ReadUInt32(4) ||
                revision!=a.ReadUInt32(8) || so!=a.ReadUInt32(20) || ss!=a.ReadUInt32(24) || sc!=a.ReadUInt32(28) ||
                ro!=a.ReadUInt32(32) || rs!=a.ReadUInt32(36) || rc!=a.ReadUInt32(40)){
                r.Status=AppLang.T(210,"HWiNFO 갱신 중");return r;
            }
            if(best>0){r.Poll=poll;r.Recent=poll>now-5;r.Temp=best;r.Status="CPU Package";}
            return r;
        }

        private static void Shared(string name,Action<MemoryMappedViewAccessor> read)
        {
            using(var m=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read))
            using(var a=m.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read))read(a);
        }

        internal static GameMetrics Read()
        {
            var r=new GameMetrics();
            try{
                Shared(@"Global\HWiNFO_SENS_SM2",a=>r=Hwi(a,DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            }catch(FileNotFoundException){}catch(UnauthorizedAccessException){r.Status=AppLang.T(211,"HWiNFO 읽기 권한 없음");}
            catch(Exception e){r.Status=AppLang.T(212,"온도 읽기 불가");r.Layout=e.GetType().Name;}
            return r;
        }
    }

    internal enum Stage { Smart, Performance, Cool, Protect }

    // CPU seconds / elapsed seconds for the matched process only. One short-lived
    // limited query per sensor tick. No performance counter, hook or extra timer.
    internal sealed class GameDemand {
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr p,out long created,out long ended,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr p);
        uint previous;
        long birth,cpu;
        double at;
        internal static double Now {get{return (double)System.Diagnostics.Stopwatch.GetTimestamp()/System.Diagnostics.Stopwatch.Frequency;}}
        internal double? Sample(uint id,long created,long total,double now){
            double dt=now-at;
            bool valid=id!=0 && previous==id && birth==created && total>=cpu && dt>=.4 && dt<=3.5;
            double cores=(total-cpu)*1e-7;
            previous=id;birth=created;cpu=total;at=now;
            return valid?(double?)(cores/dt):null;
        }
        internal double? Read(uint id,double now){
            if(id!=0){
                var h=OpenProcess(0x1000,false,id);
                if(h!=IntPtr.Zero)try{
                    long start,end,k,u;
                    if(GetProcessTimes(h,out start,out end,out k,out u) && end==0)
                        return Sample(id,start,k+u,now);
                }finally{CloseHandle(h);}
            }
            previous=0;return null;
        }
    }

    internal sealed class HeatPolicy {
        internal Stage Level;
        internal bool Cool {get{return Level==Stage.Cool || Level==Stage.Protect;}}
        internal double Max;
        internal int HotSamples,Valid,Entries;
        internal long LastPoll;
        internal double? Demand;
        internal string Reason="start";
        double high=-1,low=-1,hot=-1,lastValid=-1,lastTick=-1,rearm;
        int cold;
        internal bool Observe(GameMetrics sample){return Observe(sample,null,GameDemand.Now);}
        internal bool Observe(GameMetrics sample,double? demand,double now){
            Demand=demand;
            bool gap=lastTick>=0 && (now-lastTick>3.5 || now<lastTick);
            lastTick=now;
            double t=sample.Temp??-1;
            bool valid=t>=5 && t<=115 && sample.Poll>0 && sample.Poll>=LastPoll;
            bool fresh=valid && sample.Poll>LastPoll;
            bool expired=lastValid<0 || now-lastValid>=5;
            if(gap || expired || !valid){
                hot=high=low=-1;cold=0;
            }
            if(!valid || (!fresh && expired)){
                if(Level==Stage.Performance)return Set(Stage.Smart,"sensor lost",now);
                return false; // never raise a thermal limit on a missing reading
            }
            if(fresh){
                if(LastPoll>0 && sample.Poll-LastPoll>5){hot=high=low=-1;cold=0;}
                lastValid=now;LastPoll=sample.Poll;Max=Math.Max(t,Max);Valid++;
                if(t>=80)HotSamples++;
                if(t>=82){if(hot<0)hot=now;}else hot=-1;
                cold=t<70?Math.Min(cold+1,3):0;
                if(Level==Stage.Protect){
                    if(t<=75)return Set(Stage.Smart,"temperature <=75",now);
                    if(t<=79)return Set(Stage.Cool,"temperature <=79",now);
                    return false;
                }
                if(hot>=0 && now-hot>=5)return Set(Stage.Protect,"temperature >=82 for 5s",now);
                if(t>=78)return Set(Stage.Cool,"temperature >=78",now);
                if(Level==Stage.Cool)return t<=75 && Set(Stage.Smart,"temperature <=75",now);
                if(Level==Stage.Performance && t>=73)return Set(Stage.Smart,"temperature >=73",now);
            }
            if(Cool)return false;
            if(Level==Stage.Performance){
                if(gap || expired || !sample.Recent)return Set(Stage.Smart,"sensor gap",now);
                if(!demand.HasValue || demand.Value<1.25){
                    if(low<0)low=now;
                    if(now-low>=5)return Set(Stage.Smart,"demand low or unavailable",now);
                }else low=-1;
                return false;
            }
            if(t<70 && now>=rearm && sample.Recent && demand.HasValue && demand.Value>=2){
                if(high<0)high=now;
                if(fresh && cold>=2 && now-high>=3)return Set(Stage.Performance,"temperature <70 and demand >=2 for 3s",now);
            }else high=-1;
            return false;
        }
        bool Set(Stage next,string reason,double now){
            if(next==Level)return false;
            if(Level==Stage.Performance)rearm=now+10;
            if(next==Stage.Cool && !Cool)Entries++;
            Level=next;Reason=reason;high=low=-1;cold=0;
            return true;
        }
        internal string Detail(){
            return Level+" "+Reason+" CPUeq="+(Demand.HasValue?Demand.Value.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"NA");
        }
        internal static void Retarget(List<SavedLimit> caps,Stage level){
            uint p=level==Stage.Performance?3400u:level==Stage.Cool?2800u:level==Stage.Protect?2600u:3000u;
            uint e=level==Stage.Performance?2200u:level==Stage.Cool?1800u:level==Stage.Protect?1600u:2000u;
            // P >= 2400, E 1600..2200, LP 1500. Never overwrite pre-game AC/DC.
            foreach(var r in caps){
                if(r.Target>=2400)r.Target=p;
                else if(r.Target>1500)r.Target=e;
            }
        }
    }

    internal sealed class SchemeWatch : IDisposable
    {
        private RegistryKey key;
        private AutoResetEvent signal;
        private RegisteredWaitHandle registration;
        internal Action Start;
        private volatile bool fired;
        [DllImport("advapi32.dll",ExactSpelling=true)]
        private static extern int RegNotifyChangeKeyValue(SafeRegistryHandle key,bool subtree,uint filter,SafeWaitHandle evt,bool asyncMode);
        internal bool Active { get{return key!=null;} }
        private void Arm()
        {
            // LastSet and name change; called on the persistent window thread.
            if(RegNotifyChangeKeyValue(key.Handle,true,5,signal.SafeWaitHandle,true)!=0){Dispose();return;}
            var expected=signal;
            registration=ThreadPool.RegisterWaitForSingleObject(expected,(o,timeout)=>{
                if(!ReferenceEquals(expected,signal))return;
                fired=true;var notify=Start;if(notify!=null)notify();
            },null,Timeout.Infinite,true);
        }
        internal void Open(Guid id)
        {
            Dispose();
            try{
                key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\"+
                    id+@"\54533251-82be-4824-96c1-47b60b740d00",false);
                if(key!=null){signal=new AutoResetEvent(false);Arm();}
            }catch{Dispose();}
        }
        internal bool Changed()
        {
            try{
                if(key==null || !fired)return false;
                fired=false;
                Arm();return true;
            }catch{Dispose();return false;}
        }
        public void Dispose()
        {
            if(registration!=null){registration.Unregister(null);registration=null;}
            if(key!=null){key.Dispose();key=null;}
            fired=false;
            if(signal!=null){signal.Dispose();signal=null;}
        }
    }
}
