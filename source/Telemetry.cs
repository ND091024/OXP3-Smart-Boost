using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace OXP3Boost
{
    internal class CoreReading
    {
        internal int Id, Class, Base, MHz;
        internal string Label;
        internal IntPtr Handle;
        internal double Ratio=-1;

        internal static string ClassLabel(int[] layout,int c)
        {
            if(layout.SequenceEqual(new[]{4,8,2}))return new[]{"LP E","E","P"}[c];
            if(layout.SequenceEqual(new[]{12,2}))return c==1?"P":"E+LP";
            if(layout.SequenceEqual(new[]{4,10}))return c==0?"LP E":"P+E";
            return "C"+c;
        }
        internal static int Estimate(int nominal,double perf)
        {
            if(nominal<=0 || !(perf>0 && perf<1000))return 0;
            double mhz=nominal*perf/100.0;
            return mhz>10000?0:(int)Math.Round(mhz);
        }
        internal static CoreReading[] Decode(byte[] records)
        {
            int[] layout=Topology.Parse(records); // checks sizes before field access
            var cores=new List<CoreReading>();
            for(int p=0;p<records.Length;p+=BitConverter.ToInt32(records,p)){
                if(BitConverter.ToInt32(records,p+4)!=0)continue;
                if(BitConverter.ToUInt16(records,p+12)!=0)throw new IOException(AppLang.T(188,"다중 CPU 그룹은 지원되지 않습니다."));
                int c=records[p+18];
                cores.Add(new CoreReading{Id=records[p+14],Class=c,Label=ClassLabel(layout,c)});
            }
            if(cores.Count==0)throw new IOException(AppLang.T(189,"CPU 정보를 읽지 못했습니다."));
            return cores.OrderByDescending(x=>x.Class).ThenBy(x=>x.Id).ToArray();
        }
    }

    // Only Microsoft performance counters. CurrentMhz is a requested P-state, so
    // never substitute it (or the configured ceiling) for the measured interval.
    internal sealed class ClockReader : IDisposable
    {
        [StructLayout(LayoutKind.Explicit,Size=16)]
        private struct CounterValue {
            [FieldOffset(0)] public uint Status;
            [FieldOffset(8)] public double Value;
        }
        [DllImport("pdh.dll",ExactSpelling=true)]private static extern uint PdhOpenQueryW(IntPtr source,UIntPtr data,out IntPtr query);
        [DllImport("pdh.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]private static extern uint PdhAddEnglishCounterW(IntPtr query,string path,UIntPtr data,out IntPtr handle);
        [DllImport("pdh.dll")]private static extern uint PdhCollectQueryData(IntPtr q);
        [DllImport("pdh.dll")]private static extern uint PdhGetFormattedCounterValue(IntPtr h,uint format,IntPtr type,out CounterValue value);
        [DllImport("pdh.dll")]private static extern uint PdhCloseQuery(IntPtr q);
        [DllImport("powrprof.dll")]private static extern int CallNtPowerInformation(int level,IntPtr input,uint inputLen,[Out] uint[] output,uint outputLen);

        private IntPtr query;
        private CoreReading[] rows;
        private DateTime last;
        private static void Check(uint result)
        {
            if(result!=0)throw new IOException(AppLang.T(190,"Windows 성능 카운터 오류 0x")+result.ToString("X8"));
        }
        private void Open()
        {
            rows=CoreReading.Decode(Topology.Records());
            int count=Math.Max(rows.Length,rows.Max(x=>x.Id)+1);
            var data=new uint[count*6];
            if(CallNtPowerInformation(11,IntPtr.Zero,0,data,(uint)data.Length*4)==0){
                foreach(var c in rows)
                    for(int i=0;i<data.Length;i+=6)
                        if(data[i]==c.Id && data[i+1]>=100 && data[i+1]<=10000)c.Base=(int)data[i+1];
            }
            Check(PdhOpenQueryW(IntPtr.Zero,UIntPtr.Zero,out query));
            foreach(var c in rows){
                string path=@"\Processor Information(0,"+c.Id+@")\% Processor Performance";
                if(PdhAddEnglishCounterW(query,path,UIntPtr.Zero,out c.Handle)!=0)c.Handle=IntPtr.Zero;
            }
            if(!rows.Any(c=>c.Handle!=IntPtr.Zero))throw new IOException(AppLang.T(191,"코어 성능 카운터를 사용할 수 없습니다."));
        }
        internal CoreReading[] Collect(bool reset)
        {
            if(query==IntPtr.Zero)Open();
            Check(PdhCollectQueryData(query));
            var now=DateTime.UtcNow;
            bool warmed=!reset && (now-last).TotalSeconds<6;
            last=now;
            var snapshot=new List<CoreReading>();
            foreach(var c in rows){
                var item=new CoreReading{Class=c.Class,Label=c.Label,Base=c.Base,Id=c.Id};
                CounterValue value;
                // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100. Turbo may exceed nominal.
                if(warmed && c.Handle!=IntPtr.Zero && PdhGetFormattedCounterValue(c.Handle,0x8200,IntPtr.Zero,out value)==0 &&
                    value.Status<=1 && value.Value>0 && value.Value<1000){
                    item.Ratio=value.Value;
                    item.MHz=CoreReading.Estimate(c.Base,value.Value);
                }
                snapshot.Add(item);
            }
            return snapshot.ToArray();
        }
        public void Dispose()
        {
            if(query!=IntPtr.Zero){PdhCloseQuery(query);query=IntPtr.Zero;}
            last=DateTime.MinValue;
        }
    }

    internal sealed class PlanSample
    {
        internal Guid Plan;
        internal uint[] Boost;
        internal readonly Dictionary<int,uint[]> Limits=new Dictionary<int,uint[]>();
        internal readonly List<string> Differences=new List<string>();
        internal readonly List<string> Expected=new List<string>();
        internal bool Drift {get{return Differences.Count!=0;}}
        internal static string Cap(uint value){return value==0?AppLang.T(192,"무제한"):value.ToString();}
        internal string Display(int k,int side)
        {
            if(!Limits.ContainsKey(k))return "—";
            var limit=Limits[k];
            if(side<0 && limit[0]!=limit[1])return Cap(limit[0])+"/"+Cap(limit[1]);
            return Cap(limit[Math.Max(0,side)]);
        }
        internal static string PairText(uint[] pair)
        {
            return pair[0]==pair[1]?Cap(pair[0]):Cap(pair[0])+"/"+Cap(pair[1]);
        }
        internal void Compare(SavedLimit r)
        {
            var wanted=new[]{r.Limited(r.AC),r.Limited(r.DC)};
            uint[] actual;
            if(!Limits.TryGetValue(r.Index,out actual))throw new IOException("C"+r.Index+AppLang.T(193," 상한 조회 불가"));
            Expected.Add("C"+r.Index+" "+PairText(wanted));
            if(wanted.SequenceEqual(actual))return;
            string source=actual[0]==wanted[0]?AppLang.T(47,"배터리"):actual[1]==wanted[1]?AppLang.T(46,"어댑터"):AppLang.T(194,"양쪽");
            string delta=source==AppLang.T(194,"양쪽")?PairText(wanted)+"→"+PairText(actual):
                source==AppLang.T(47,"배터리")?Cap(wanted[1])+"→"+Cap(actual[1]):Cap(wanted[0])+"→"+Cap(actual[0]);
            Differences.Add("C"+r.Index+" "+source+" "+delta);
        }
        internal string Observed()
        {
            return String.Join("  ",Limits.OrderByDescending(a=>a.Key).Select(a=>"C"+a.Key+" "+PairText(a.Value)));
        }
    }

    internal static partial class PowerPolicy
    {
        internal static PlanSample Inspect(bool compare)
        {
            Guid id=Active();
            var snapshot=new PlanSample{Plan=id,Boost=Read(id)};
            var record=BoostLedger.Load().For(id);
            for(int k=0;k<Frequencies.Length;k++){
                try{snapshot.Limits[k]=ReadPair(id,Frequencies[k]);}
                catch(System.ComponentModel.Win32Exception){
                    if(record.Caps.Any(c=>c.Index==k))throw;
                }
            }
            if(compare && record.Pending)
                foreach(var r in record.Caps.OrderByDescending(x=>x.Index))snapshot.Compare(r);
            if(Active()!=id)throw new IOException(AppLang.T(195,"전원 관리 옵션 전환 중"));
            return snapshot;
        }
    }

    internal sealed class Incidents
    {
        internal int Changes,Recovered;
        internal bool Waiting;
        internal DateTime Since;
        internal string Last="";
        internal string Observe(PlanSample snap,DateTime now)
        {
            if(!snap.Drift)return null;
            string detail=String.Join(", ",snap.Differences);
            if(!Waiting){Changes++;Waiting=true;Since=now;}
            else if(Last==detail)return null;
            Last=detail;
            return AppLang.T(196,"상한 변경 #")+Changes+" · "+detail;
        }
        internal string Confirm(PlanSample snap,DateTime now)
        {
            if(!Waiting || snap.Drift || snap.Expected.Count==0)return null;
            Recovered++;Waiting=false;
            return AppLang.T(197,"복구 확인 #")+Changes+" · "+String.Join("  ",snap.Expected)+" MHz · "+Math.Max(0,(now-Since).TotalSeconds).ToString("0.0")+AppLang.T(198,"초");
        }
    }
}
