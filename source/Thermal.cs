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
        internal double? Temp,Fps;
        internal long Poll;
        internal uint FrameStamp;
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
                if(a.ReadUInt32(pos)!=1 || (a.ReadByte(pos+12)|32)!=99)continue;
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
            if(best>0){r.Poll=poll;r.Temp=best;r.Status="CPU Package";}
            return r;
        }

        // RTSS 2.x: only the foreground game's already published frame interval.
        internal void Frames(MemoryMappedViewAccessor a,uint pid,uint tick)
        {
            if(pid==0 || a.Capacity<36 || a.ReadUInt32(0)!=0x52545353 || (a.ReadUInt32(4)>>16)!=2)return;
            long stride=a.ReadUInt32(8),off=a.ReadUInt32(12),count=a.ReadUInt32(16);
            if(stride<284 || off<36 || count>4096 || off+count*stride>a.Capacity)return;
            for(int i=0;i<count;i++){
                long p=off+i*stride;
                if(a.ReadUInt32(p)!=pid)continue;
                uint end=a.ReadUInt32(p+272),ms=unchecked(end-a.ReadUInt32(p+268)),n=a.ReadUInt32(p+276);
                if(ms<50 || ms>5000 || unchecked(tick-end)>3000 || n==0 || a.ReadUInt32(p+272)!=end || a.ReadUInt32(p)!=pid)return;
                double fps=1000.0*n/ms;
                if(fps>0 && fps<1000){Fps=fps;FrameStamp=end;}
                return;
            }
        }

        private static void Shared(string name,Action<MemoryMappedViewAccessor> read)
        {
            using(var m=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read))
            using(var a=m.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read))read(a);
        }
        private static DateTime nextRtss;
        internal static GameMetrics Read(uint game)
        {
            var r=new GameMetrics();
            try{
                Shared(@"Global\HWiNFO_SENS_SM2",a=>r=Hwi(a,DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            }catch(FileNotFoundException){}catch(UnauthorizedAccessException){r.Status=AppLang.T(211,"HWiNFO 읽기 권한 없음");}
            catch(Exception e){r.Status=AppLang.T(212,"온도 읽기 불가");r.Layout=e.GetType().Name;}
            if(game!=0 && r.Temp.HasValue && DateTime.UtcNow>=nextRtss)
                try{Shared("RTSSSharedMemoryV2",a=>r.Frames(a,game,unchecked((uint)Environment.TickCount)));}
                catch(Exception){nextRtss=DateTime.UtcNow.AddSeconds(15);}
            return r;
        }
    }

    internal sealed class HeatPolicy
    {
        internal bool Cool;
        internal double Max;
        internal int HotSamples,Valid,Entries;
        internal long LastPoll;
        internal bool Observe(GameMetrics sample)
        {
            // No temperature guess and no clock increase from a stale/missing sample.
            if(!sample.Temp.HasValue || sample.Poll<=LastPoll)return false;
            double t=sample.Temp.Value;
            if(!(t>=5 && t<=115))return false;
            LastPoll=sample.Poll;
            Max=Math.Max(t,Max);Valid++;
            if(t>=80)HotSamples++;
            bool prior=Cool;
            if(t>=78 && !Cool){Cool=true;Entries++;}
            else if(t<=75)Cool=false;
            return prior!=Cool;
        }

        // The ledger's Target stores the currently applied cap. The original
        // pre-game AC/DC limits always survive changes between the two stages.
        internal static void Retarget(List<SavedLimit> caps,bool cool)
        {
            bool common=caps.All(r=>r.Target>=2400);
            foreach(var r in caps){
                if(common || r.Target>=2400)r.Target=cool?2800u:3000u;
                else if(r.Target>1500)r.Target=cool?1800u:2000u;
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
