using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace OXP3Boost
{
    internal enum Profile { Off, Smart, Full }

    internal static class Profiles
    {
        internal static bool IsFull(Settings settings, string file)
        {
            return settings.FullGames.Any(p => Native.Same(p, file));
        }

        internal static void Choose(Settings settings, string file, bool full)
        {
            settings.FullGames.RemoveAll(p => Native.Same(p, file));
            if (full && settings.Games.Any(p=>Native.Same(p,file))) settings.FullGames.Add(file);
        }

        // The power plan is shared. A positive Full match always wins.
        internal static Profile? Sample(string[] paths, string[] full, Func<string[],Match> find)
        {
            var selected=paths.Where(p=>full.Contains(p,StringComparer.OrdinalIgnoreCase)).ToArray();
            Match high=selected.Length==0 ? Match.NotRunning : find(selected);
            if(high==Match.Running)return Profile.Full;
            if(high==Match.Unknown)return null;
            var normal=paths.Except(selected,StringComparer.OrdinalIgnoreCase).ToArray();
            Match low=normal.Length==0 ? Match.NotRunning : find(normal);
            if(low==Match.Unknown)return null;
            return low==Match.Running ? Profile.Smart : Profile.Off;
        }
    }

    public sealed class SavedLimit
    {
        public int Index;
        public uint AC, DC, Target;
        internal uint Limited(uint before) { return before==0 ? Target : Math.Min(Target,before); }
    }

    internal static class Topology
    {
        [DllImport("kernel32.dll",SetLastError=true)]
        private static extern bool GetSystemCpuSetInformation(IntPtr buf,uint size,out uint returned,IntPtr process,uint flags);

        internal static int[] Parse(byte[] bytes)
        {
            var cores=new Dictionary<int,int>();
            int at=0;
            while(at<bytes.Length){
                if(bytes.Length-at<8)throw new InvalidDataException(AppLang.T(177,"CPU 정보 길이 오류"));
                int size=BitConverter.ToInt32(bytes,at);
                if(size<8 || size>bytes.Length-at)throw new InvalidDataException(AppLang.T(178,"CPU 정보 형식 오류"));
                if(BitConverter.ToInt32(bytes,at+4)==0){
                    if(size<20)throw new InvalidDataException(AppLang.T(179,"CPU 그룹 정보 오류"));
                    // SYSTEM_CPU_SET_INFORMATION.CpuSet.Group/CoreIndex/EfficiencyClass
                    int key=(BitConverter.ToUInt16(bytes,at+12)<<8) | bytes[at+15];
                    cores[key]=bytes[at+18];
                }
                at+=size;
            }
            if(cores.Count==0 || cores.Values.Any(n=>n>2))return new int[0];
            return Enumerable.Range(0,cores.Values.Max()+1).Select(k=>cores.Values.Count(n=>n==k)).ToArray();
        }

        private static int[] Read(){return Parse(Records());}
        internal static byte[] Records()
        {
            uint size;
            GetSystemCpuSetInformation(IntPtr.Zero,0,out size,IntPtr.Zero,0);
            if(size==0 || size>1048576)throw new Win32Exception(Marshal.GetLastWin32Error());
            IntPtr memory=Marshal.AllocHGlobal((int)size);
            try{
                uint count;
                if(!GetSystemCpuSetInformation(memory,size,out count,IntPtr.Zero,0) || count>size)
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                var bytes=new byte[count];
                Marshal.Copy(memory,bytes,0,(int)count);
                return bytes;
            }finally{Marshal.FreeHGlobal(memory);}
        }

        internal static int[] Detect()
        {
            try{return Read();}
            catch(Exception e){Paths.Log(AppLang.T(180,"CPU 그룹 확인 실패 ")+e.Message);return new int[0];}
        }

        // Only assign low ceilings when class counts match the G3 Extreme layout.
        internal static uint[] Targets(int[] cores)
        {
            if(cores.SequenceEqual(new[]{4,8,2}))return new uint[]{1500,2000,3000};
            if(cores.SequenceEqual(new[]{12,2}))return new uint[]{2000,3000};
            if(cores.SequenceEqual(new[]{4,10}))return new uint[]{1500,3000};
            return new uint[]{3000,3000,3000};
        }
    }

    internal static partial class PowerPolicy
    {
        internal static readonly Guid[] Frequencies={
            new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e100"),
            new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e101"),
            new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e102")
        };

        private static uint[] ReadPair(Guid id,Guid setting)
        {
            uint a,d;
            Check(PowerReadACValueIndex(IntPtr.Zero,ref id,ref group,ref setting,out a));
            Check(PowerReadDCValueIndex(IntPtr.Zero,ref id,ref group,ref setting,out d));
            return new[]{a,d};
        }

        private static void WritePair(Guid id,Guid setting,uint ac,uint dc)
        {
            var current=ReadPair(id,setting);
            if(current[0]!=ac)Check(PowerWriteACValueIndex(IntPtr.Zero,ref id,ref group,ref setting,ac));
            if(current[1]!=dc)Check(PowerWriteDCValueIndex(IntPtr.Zero,ref id,ref group,ref setting,dc));
        }

        private static List<SavedLimit> Snapshot(Guid id)
        {
            var cores=Topology.Detect();
            var targets=Topology.Targets(cores);
            var result=new List<SavedLimit>();
            for(int k=0;k<targets.Length;k++){
                try{
                    var pair=ReadPair(id,Frequencies[k]);
                    result.Add(new SavedLimit{Index=k,AC=pair[0],DC=pair[1],Target=targets[k]});
                } catch(Win32Exception ex) {
                    if(ex.NativeErrorCode!=2 && ex.NativeErrorCode!=1168 && ex.NativeErrorCode!=50)throw;
                }
            }
            if(!result.Any(r=>r.Index==0))throw new IOException(AppLang.T(181,"Smart 주파수 설정을 읽지 못했습니다. 해당 게임의 Full 모드를 사용하세요."));
            if(result.Count!=targets.Length)foreach(var r in result)r.Target=3000;
            Paths.Log(AppLang.T(182,"Smart · CPU 그룹별 코어 수 [")+String.Join(",",cores)+"] · "+LimitText(result));
            return result;
        }

        internal static string LimitText(List<SavedLimit> caps)
        {
            if(caps.Count==0)return AppLang.T(183,"추가 제한 없음");
            var values=caps.OrderByDescending(r=>r.Index).Select(r=>{
                uint a=r.Limited(r.AC),d=r.Limited(r.DC);
                return a==d?a.ToString():a+"("+d+")";
            });
            string label=caps.All(r=>r.Target>=2800)?AppLang.T(184,"공통 제한"):
                caps.Count==3?"P/E/LP":caps[0].Target>=1800?"P/E+LP":"P+E/LP";
            return label+" "+String.Join(" / ",values)+" MHz";
        }

        private static bool CapsMatch(Guid id,PlanRecord record,bool limited)
        {
            foreach(var r in record.Caps){
                var actual=ReadPair(id,Frequencies[r.Index]);
                if(actual[0]!=(limited?r.Limited(r.AC):r.AC) || actual[1]!=(limited?r.Limited(r.DC):r.DC))return false;
            }
            return true;
        }

        internal static bool Matches(Guid id,Profile mode)
        {
            var record=BoostLedger.Load().For(id);
            bool smart=mode==Profile.Smart;
            return !record.NeedsApply && Read(id).All(n=>n==Mode(mode!=Profile.Off)) &&
                smart==(record.Caps.Count>0) && CapsMatch(id,record,smart);
        }

        internal static void Set(BoostLedger state,Guid id,Profile mode,bool cool=false)
        {
            var record=state.For(id);
            bool on=mode!=Profile.Off, smart=mode==Profile.Smart;
            var before=Read(id);
            uint value=Mode(on);
            if(smart && record.Caps.Count==0)record.Caps=Snapshot(id);
            if(smart)HeatPolicy.Retarget(record.Caps,cool);
            bool capsChanged=!CapsMatch(id,record,smart);
            record.NeedsApply |= before.Any(n=>n!=value) || capsChanged;
            if(on)record.Pending=true;
            state.Save(); // journal the original AC/DC values before the first Windows write
            if(!on)WritePair(id,boost,0,0);
            if(capsChanged)foreach(var r in record.Caps)
                WritePair(id,Frequencies[r.Index],smart?r.Limited(r.AC):r.AC,smart?r.Limited(r.DC):r.DC);
            if(on)WritePair(id,boost,value,value);
            if(record.NeedsApply && Active()==id)Check(PowerSetActiveScheme(IntPtr.Zero,ref id));
            if(!Read(id).All(n=>n==value) || !CapsMatch(id,record,smart))
                throw new IOException(AppLang.T(185,"전원 정책 또는 주파수 상한 확인 실패"));
            if(!smart)record.Caps.Clear();
            record.NeedsApply=false;
            record.Pending=on;
            state.Save();
        }

        internal static string DescribeCaps(Guid id)
        {
            var record=BoostLedger.Load().For(id);
            if(record.Caps.Count==0)return AppLang.T(186,"앱 제한 없음");
            return CapsMatch(id,record,true)?"Smart · "+LimitText(record.Caps):AppLang.T(187,"주파수 설정 재확인 필요");
        }
    }
}
