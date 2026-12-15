// Watcher, BackgroundBoost, policy verification and cap writes extracted from TEST16.
// Fake Windows registry/power, SQLite, process list, UI, and deterministic clock only.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using System.Linq;
namespace OXP3Boost {
    static class Clock {internal static DateTime Now=new DateTime(2026,12,15,13,49,34);}
    class Settings{
        internal bool Enabled=true,PendingOff;
        internal List<string> Games=new List<string>{"FC27.exe"},FullGames=new List<string>();
        internal List<GamePower> Adaptive=new List<GamePower>{new GamePower{File="FC27.exe"}};
    }
    static class AppLang{internal static string T(int n,string s){return s;}}
    static class Paths{internal static void Save(Settings s){} internal static void Log(string s){}}
    static class BootLog{internal static void Add(string a,uint b,string c,string d){Console.WriteLine(Clock.Now.ToString("HH:mm:ss")+" "+a+" "+d);}}
    static class Native{internal static bool Same(string a,string b){return a==b;} internal static IntPtr GetForegroundWindow(){return IntPtr.Zero;}}
    static class Processes{internal static Match Find(string[] p){return GameScan.Current;}}
    static class GameScan{
        internal static string Matched="FC27.exe";
        internal static Match Current=Match.Running;
        internal static Profile? Detect(string[] games,string[] full){
            if(Current==Match.Unknown)return null;
            return games.Contains("FC27.exe") && Current==Match.Running?Profile.Smart:Profile.Off;
        }
    }
    static class ConsoleBoostStore{
        internal static string DefaultPath="";
        internal static bool On,Busy;
        internal static bool Read(string path){return On;}
        internal static void Sync(string p,bool b,Action f,Func<bool> valid){
            if(Busy || !valid())throw new IOException("busy");
            f();On=b;
        }
    }
    class BoostLedger{
        internal bool VendorPending;
        internal List<PlanRecord> Plans=new List<PlanRecord>();
        static BoostLedger ledger=new BoostLedger();
        internal static BoostLedger Load(){return ledger;}
        internal PlanRecord For(Guid id){
            if(Plans.Count==0)Plans.Add(new PlanRecord{Id=id.ToString()});
            return Plans.Single();
        }
        internal void Save(){}
    }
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

    internal enum Match { Unknown, NotRunning, Running }

    internal sealed class WatchPolicy
    {
        internal bool Pending { get; private set; }
        private DateTime? absentSince;

        internal WatchPolicy(bool pending) { Pending = pending; }

        internal bool? Decide(bool enabled, Match match, DateTime now)
        {
            if (match == Match.Unknown) { absentSince = null; return null; }
            if (match == Match.Running)
            {
                absentSince = null;
                if (enabled || Pending) return true;
                return null;
            }
            if (!Pending) return null;
            if (!absentSince.HasValue) absentSince = now;
            if ((now - absentSince.Value).TotalSeconds >= 3) return false;
            return null;
        }

        internal void Begin() { Pending = true; }
        internal void Finish() { Pending = false; absentSince = null; }
    }

    internal sealed class ExitWhenIdle
    {
        private DateTime? idleSince;

        internal void Reset() { idleSince=null; }

        internal bool Ready(Match match, bool pending, bool testing, DateTime now)
        {
            if (match != Match.NotRunning || pending || testing) {
                idleSince = null;
                return false;
            }
            if (!idleSince.HasValue) idleSince = now;
            return now - idleSince.Value >= TimeSpan.FromSeconds(3);
        }
    }

    internal sealed class Outcome
    {
        internal readonly bool Verified;
        internal readonly string Message;
        internal Outcome(bool ok, string message) { Verified = ok; Message = message; }
    }

    public sealed class PlanRecord
    {
        public string Id;
        public bool Pending, NeedsApply;
        public List<SavedLimit> Caps = new List<SavedLimit>();
    }

    internal static class BackgroundBoost
    {
        internal static bool Matches(Guid plan, Profile mode)
        {
            return plan != Guid.Empty && PowerPolicy.Active() == plan && PowerPolicy.Matches(plan, mode) &&
                ConsoleBoostStore.Read(ConsoleBoostStore.DefaultPath) == (mode!=Profile.Off);
        }

        internal static Outcome Apply(Profile mode, Func<bool> wanted,Stage stage=Stage.Smart)
        {
            bool on=mode!=Profile.Off;
            var state=BoostLedger.Load();
            Guid plan=PowerPolicy.Active();
            if(!wanted())return new Outcome(false,AppLang.T(6,"게임 상태 변경 · 전환 보류"));
            foreach(var item in state.Plans)
                if(item.NeedsApply || item.Caps.Count>0)item.Pending=true;
            foreach(var old in state.Plans.Where(r=>r.Pending && r.Id!=plan.ToString()).ToArray()){
                if(!wanted())return new Outcome(false,AppLang.T(6,"게임 상태 변경 · 전환 보류"));
                var id=new Guid(old.Id);
                try{PowerPolicy.Read(id);}
                catch(System.ComponentModel.Win32Exception ex){
                    if(ex.NativeErrorCode!=2)throw;
                    // Drop a deleted plan only if it no longer has a processor subgroup.
                    if(PowerPolicy.HasPlan(id))throw;
                    state.Plans.Remove(old);state.Save();continue;
                }
                PowerPolicy.Set(state,id,Profile.Off);
            }
            // Release caps even when the OEM database is temporarily inaccessible.
            if(!on && state.For(plan).Pending){
                if(!wanted())return new Outcome(false,AppLang.T(78,"게임 재실행 · OFF 보류"));
                PowerPolicy.Set(state,plan,Profile.Off);
            }
            bool applying=false;
            try{
                ConsoleBoostStore.Sync(ConsoleBoostStore.DefaultPath,on,delegate{
                    if(PowerPolicy.Active()!=plan)throw new IOException(AppLang.T(79,"활성 전원 관리 옵션 변경 · 재시도 대기"));
                    if(on){state.VendorPending=true;state.Save();}
                    applying=true;
                    PowerPolicy.Set(state,plan,mode,stage);
                },wanted);
            }catch(Exception ex){
                if(applying && on && state.For(plan).Pending){
                    try{PowerPolicy.Set(state,plan,Profile.Off);}
                    catch(Exception rollback){Paths.Log(AppLang.T(80,"복원 재시도 필요 ")+rollback.Message);}
                }
                throw new IOException((on?mode.ToString():"OFF")+" · "+ex.Message,ex);
            }
            if(!Matches(plan,mode))return new Outcome(false,AppLang.T(81,"외부 설정 변경 · 재확인 대기"));
            if(!on && state.VendorPending){state.VendorPending=false;state.Save();}
            string desc=mode==Profile.Smart?"Smart · "+PowerPolicy.LimitText(state.For(plan).Caps):
                mode==Profile.Full?AppLang.T(82,"Full · 앱 제한 없음"):AppLang.T(83,"OFF · 앱 제한 해제");
            return new Outcome(true,desc+AppLang.T(84," · Windows 정책 및 콘솔 설정 확인"));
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


    internal static partial class PowerPolicy {
        static Guid plan=Guid.NewGuid(),boost=Guid.NewGuid();
        static Guid[] Frequencies={Guid.NewGuid(),Guid.NewGuid()};
        internal static uint[] ac={0,0},dc={0,0},modePair={0,0};
        internal static Guid Active(){return plan;}
        internal static Guid TryActive(){return plan;}
        internal static uint Mode(bool b){return b?2u:0u;}
        static int PowerSetActiveScheme(IntPtr a,ref Guid id){return 0;}
        static void Check(int n){}
        static void WritePair(Guid id,Guid item,uint a,uint d){
            if(item==boost)modePair=new[]{a,d};
            else{int i=Array.IndexOf(Frequencies,item);ac[i]=a;dc[i]=d;}
        }
        internal static uint[] Read(Guid id){return modePair;}
        static uint[] ReadPair(Guid id,Guid item){int i=Array.IndexOf(Frequencies,item);return new[]{ac[i],dc[i]};}
        internal static string LimitText(List<SavedLimit> caps){return "";}
        internal static bool HasPlan(Guid id){return true;}
        static List<SavedLimit> Snapshot(Guid id){
            return new List<SavedLimit>{new SavedLimit{Index=0,AC=ac[0],DC=dc[0],Target=2000},new SavedLimit{Index=1,AC=ac[1],DC=dc[1],Target=3000}};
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

        internal static void Set(BoostLedger state,Guid id,Profile mode,Stage stage=Stage.Smart)
        {
            var record=state.For(id);
            bool on=mode!=Profile.Off, smart=mode==Profile.Smart;
            var before=Read(id);
            uint value=Mode(on);
            if(smart && record.Caps.Count==0)record.Caps=Snapshot(id);
            if(smart)HeatPolicy.Retarget(record.Caps,stage);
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


    }
    class FakeForm {
        public static FakeForm ActiveForm;
        public object processForm=null;
        public string Text="";
        public int Interval;
        public bool Visible=false,IsDisposed=false,Waiting=false;
        public IntPtr Handle=IntPtr.Zero;
    }
    class Form:FakeForm {
        Settings settings=new Settings();
        WatchPolicy policy=new WatchPolicy(false);
        ExitWhenIdle exitPolicy=new ExitWhenIdle();
        FakeForm poll=new FakeForm(),notice=new FakeForm(),incidents=new FakeForm();
        bool exiting,busy,testActive,exitRequested,handover,testSawOn,observedIdle,runningSession,targetVerified;
        Stage appliedStage;string Temp(){return "";}string StageName(Stage stage){return stage.ToString();}
        DateTime nextAttempt,nextPlanCheck,checkLimits,lastStage,cpuReport,testDeadline;
        Guid lastPlan;
        string testPath="",lastIssue="",testedPolicy="",segmentCaps="";
        Profile lastProfile,testMode;
        Profile? attemptedTarget;
        HeatPolicy heat=new HeatPolicy();
        Match lastMatch;
        int attempts,limitEvents;
        uint gamePid,lastForegroundPid;
        AutoResetEvent stopProbe=new AutoResetEvent(false);
        PlanSample latest;
        void Close(){}void UpdateScan(Match m){}void HideSettings(){}void EndCycle(){}void RecordForeground(){gamePid=13144;}
        void EventLine(string s){}void Say(string s){} void DiagnosticEvent(string s){} void Track(PlanSample s){}
        void Report(Outcome o){} void DrawButtons(){} void ShowError(Exception e){throw e;}
        void StartRecord(Profile mode,Guid plan){runningSession=true;lastProfile=mode;}
        void FinishRecord(string s){runningSession=false;}
                private void ResetAttempts()
        {
            attemptedTarget = null; attempts = 0; targetVerified = false;
            nextAttempt = DateTime.MinValue;
        }

        private async Task<Outcome> Apply(Profile mode, Func<bool> stillWanted,Stage stage=Stage.Smart)
        {
            try { return await Task.Run(() => BackgroundBoost.Apply(mode, stillWanted,stage)); }
            catch (Exception e) { return new Outcome(false, e.Message); }
        }

        DateTime previousRepair=DateTime.MinValue;
        private async Task<bool> NeedsRepair(Profile mode)
        {
            if(Clock.Now<checkLimits)return false;
            checkLimits=Clock.Now.AddSeconds(mode==Profile.Smart?2:8);
            PlanSample sample;
            try{sample=await Task.Run(()=>PowerPolicy.Inspect(mode==Profile.Smart));}
            catch(Exception e){
                latest=null;
                if(lastIssue!=e.Message){lastIssue=e.Message;DiagnosticEvent(AppLang.T(22,"정책 조회 보류 · ")+e.Message);}
                return false;
            }
            if(sample.Plan!=lastPlan){
                DiagnosticEvent(AppLang.T(23,"전원 관리 옵션 변경 · 새 계획 확인"));
                return true;
            }
            Track(sample);
            if(sample.Boost.Any(v=>v!=PowerPolicy.Mode(true))){
                DiagnosticEvent(AppLang.T(24,"부스트 변경 · 어댑터/배터리 ")+sample.Boost[0]+"/"+sample.Boost[1]);
                return true;
            }
            // Merge bursts of frequency-only writes. Never wait on a lost boost bit or plan switch.
            if(sample.Drift && !testActive && mode==Profile.Smart && !heat.Cool){
                double gap=(Clock.Now-previousRepair).TotalMilliseconds;
                if(gap>=0 && gap<1100){
                    checkLimits=previousRepair.AddMilliseconds(1100);return false;
                }
                previousRepair=Clock.Now;
            }
            if(sample.Drift && !testActive)BootLog.Add("CPU DRIFT",gamePid,"",String.Join(" ",sample.Differences).Replace("/","-"));
            return sample.Drift;
        }

        private async Task VerifiedRecord(Profile mode,Guid id)
        {
            if(mode==Profile.Off){FinishRecord(AppLang.T(25,"게임 종료 · OFF 및 상한 복원"));return;}
            StartRecord(mode,id);
            try{
                var snap=await Task.Run(()=>PowerPolicy.Inspect(mode==Profile.Smart));
                Track(snap);
                if(snap.Drift)checkLimits=DateTime.MinValue;
            }catch(Exception e){DiagnosticEvent(AppLang.T(26,"설정 읽기 지연 · ")+e.Message);}
        }
        private async Task CheckGames()
        {
            if(busy || exiting || (!settings.Enabled && !policy.Pending && !testActive && !exitRequested && !handover))return;
            if(testActive && Clock.Now>=testDeadline){
                EventLine(AppLang.T(137,"시험 시간 초과 · 마지막 실제 확인 결과를 확인하세요."));testSawOn=false;EndCycle();ResetAttempts();
            }
            busy = true;
            try
            {
                // 0.6.4 watcher sees only registered, non-SIM games allowed to own CPU policy.
                string[] paths = testActive ? settings.Games.Concat(new[]{testPath}).ToArray() :
                    settings.Games.Where(f=>GamePower.For(settings,f).OwnsCpu).ToArray();
                string[] full=new string[0];
                Func<Profile?> sample=()=>GameScan.Detect(paths,full);
                var detected=await Task.Run(sample);
                var current=!detected.HasValue?Match.Unknown:detected==Profile.Off?Match.NotRunning:Match.Running;
                if(!testActive)UpdateScan(current);
                if ((exitRequested || handover) && exitPolicy.Ready(current, policy.Pending, testActive, Clock.Now)) {
                    // Recheck after the asynchronous sample, immediately before releasing our own monitor.
                    if (Processes.Find(settings.Games.ToArray())==Match.NotRunning) { exiting=true; Close(); return; }
                    return;
                }
                if (!testActive && current==Match.NotRunning) observedIdle=true;
                if (!testActive && current==Match.Running && observedIdle) {
                    observedIdle=false;
                    if (Visible && Form.ActiveForm==this && processForm==null &&
                        Native.GetForegroundWindow()==Handle) HideSettings();
                }
                if(!testActive && current==Match.Running) RecordForeground();
                else { lastForegroundPid=0;gamePid=0; }
                if(current!=lastMatch) {
                    string change=current==Match.Running?AppLang.T(139,"등록 프로세스 실행 감지"):current==Match.NotRunning?AppLang.T(140,"등록 프로세스 종료 감지"):AppLang.T(141,"등록 경로 확인 대기");
                    EventLine(change);
                    if (!testActive) Paths.Log(change);
                }
                lastMatch = current;
                int interval=!policy.Pending && !testActive && !exitRequested && !handover && current==Match.NotRunning?1800:800;
                if(poll.Interval!=interval)poll.Interval=interval;
                if(testActive && Processes.Find(settings.Games.ToArray())!=Match.NotRunning){
                    EventLine(AppLang.T(142,"실제 게임이 감지되어 시험을 중단했습니다."));testSawOn=false;EndCycle();ResetAttempts();return;
                }
                bool? next = policy.Decide(settings.Enabled || testActive, current, Clock.Now);
                if (!next.HasValue) return;
                bool on = next.Value;
                if (on && !policy.Pending)
                {
                    settings.PendingOff = true;
                    try { Paths.Save(settings); }
                    catch { settings.PendingOff = false; throw; }
                    policy.Begin();
                }
                Profile target=on?detected.Value:Profile.Off;
                if (attemptedTarget != target)
                {
                    ResetAttempts();
                    attemptedTarget = target;
                }
                Stage desired=target==Profile.Smart && runningSession && lastProfile==Profile.Smart?heat.Level:Stage.Smart;
                if(targetVerified){
                    if(!on)return;
                    bool repair=await NeedsRepair(target);
                    if(target==Profile.Smart && desired!=appliedStage)repair=true;
                    if(!repair && Clock.Now<nextPlanCheck)return;
                    if(!repair && await Task.Run(()=>BackgroundBoost.Matches(lastPlan,target))){
                        if(!testActive && Clock.Now>=cpuReport){
                            cpuReport=Clock.Now.AddSeconds(60);
                            BootLog.Add("CPU CHECK",gamePid,GameScan.Matched,appliedStage+" DB ON AC2 DC2 "+Temp()+" "+heat.Detail());
                        }
                        nextPlanCheck=Clock.Now.AddSeconds(8);
                        return;
                    }
                    targetVerified=false;
                    attempts=0; nextAttempt=DateTime.MinValue;
                }
                if(Clock.Now<nextAttempt) {
                    return;
                }
                ++attempts;
                nextAttempt = Clock.Now.AddSeconds(attempts>=3?20:5);
                var planAtStart=PowerPolicy.TryActive();
                bool probing=testActive;
                string[] registered=settings.Games.ToArray();
                var outcome = await Apply(target, () => sample()==target &&
                    (!probing || Processes.Find(registered)==Match.NotRunning),desired);
                if(!probing){
                    string details=outcome.Verified?(on?desired.ToString()+" DB ON AC2 DC2":"DB OFF AC0 DC0"):"retry "+attempts;
                    BootLog.Add(outcome.Verified?(on?"CPU APPLIED":"CPU OFF"):"CPU WAIT",gamePid,"",details);
                }
                if (outcome.Verified)
                {
                    targetVerified = true;lastPlan=planAtStart;nextPlanCheck=Clock.Now.AddSeconds(8);
                    attempts=0;nextAttempt=DateTime.MinValue;
                    bool stageChanged=target==Profile.Smart && lastProfile==Profile.Smart && runningSession && appliedStage!=desired;
                    appliedStage=desired;
                    if(stageChanged){segmentCaps="";lastStage=Clock.Now;limitEvents++;}
                    await VerifiedRecord(target,planAtStart);
                    if(stageChanged){
                        DiagnosticEvent(StageName(desired)+" · "+segmentCaps);
                        BootLog.Add("CPU STAGE",gamePid,GameScan.Matched,desired+" "+Temp()+" "+heat.Detail()+" "+segmentCaps.Replace("/","-"));
                    }
                    if(testActive && on) {testedPolicy=outcome.Message.Split(new[]{" · Windows"},StringSplitOptions.None)[0];testSawOn=true;stopProbe.Set();EventLine(AppLang.T(145,"시험 ON 확인 · 시험 프로세스 종료 요청"));}

                    if (!on)
                    {
                        settings.PendingOff = false;
                        try { Paths.Save(settings); }
                        catch { settings.PendingOff = true; targetVerified = false; attempts = 0; throw; }
                        policy.Finish();
                        if(testActive){EventLine(testSawOn?AppLang.T(146,"시험 통과 · 실행 ON / 종료 OFF 확인"):AppLang.T(147,"시험 미완료 · ON 확인 기록 없음"));EndCycle();}
                        ResetAttempts();
                    }
                }
                if(!outcome.Verified && incidents.Waiting && runningSession && lastIssue!=outcome.Message){
                    DiagnosticEvent(AppLang.T(148,"복구 대기 · ")+outcome.Message);
                    lastIssue=outcome.Message;
                }
                if(outcome.Verified)lastIssue="";
                Report(outcome);
                if(!on && outcome.Verified && testSawOn && !testActive){
                    Say(AppLang.T(149,"통과  ·  ")+testedPolicy+AppLang.T(150," → OFF 및 상한 복구 확인"));
                    testSawOn=false;
                }
            }
            catch (Exception e)
            {
                if (notice.Text != e.Message) ShowError(e);
            }
            finally { busy = false; if (!IsDisposed && Visible) DrawButtons(); }
        }


        int count;
        void Check(bool b,string test){if(!b)throw new Exception("FAIL "+test);count++;Console.WriteLine("PASS "+test);}
        void Step(int sec){
            Clock.Now=Clock.Now.AddSeconds(sec);
            CheckGames().GetAwaiter().GetResult();
        }
        bool Smart(){return ConsoleBoostStore.On && PowerPolicy.modePair.All(x=>x==2) && PowerPolicy.ac.SequenceEqual(new uint[]{2000,3000}) && PowerPolicy.dc.SequenceEqual(new uint[]{2000,3000});}
        void Run(){
            Step(0);Check(Smart(),"0.6.4 Smart on at 13:49:34");
            PowerPolicy.ac=new uint[]{4900,4900}; Step(159); Check(Smart(),"repair first AC 4900 change");
            PowerPolicy.ac=new uint[]{0,0}; Step(4); Check(Smart(),"repair second AC reset without releasing session");
            for(int i=0;i<10;i++){PowerPolicy.ac=new uint[]{0,0};Step(3);if(!Smart())throw new Exception("retry cap");}
            Check(Smart() && policy.Pending,"no lifetime repair quota");
            PowerPolicy.modePair[1]=0;Step(3);Check(Smart(),"restore DC boost");
            ConsoleBoostStore.On=false;Step(9);Check(Smart(),"OEM DB drift re-applied");
            heat.Observe(new GameMetrics{Temp=78,Poll=1}); Step(1);
            Check(appliedStage==Stage.Cool && PowerPolicy.ac.SequenceEqual(new uint[]{1800,2800}) && ConsoleBoostStore.On,"78 C lowers caps with boost on");
            heat.Observe(new GameMetrics{Temp=76,Poll=2});Step(2);Check(appliedStage==Stage.Cool,"76 C hysteresis");
            heat.Observe(new GameMetrics{Temp=75,Poll=3});Step(1);Check(Smart(),"75 C normal caps");
            for(int i=0;i<4;i++){heat.Observe(new GameMetrics{Temp=68,Poll=10+i},3,10+i);Step(1);}
            Check(appliedStage==Stage.Performance && PowerPolicy.ac.SequenceEqual(new uint[]{2200,3400}) && PowerPolicy.dc.SequenceEqual(PowerPolicy.ac) && ConsoleBoostStore.On,"performance on both AC and DC");
            PowerPolicy.dc[1]=0;Step(3);
            Check(PowerPolicy.dc[1]==3400 && ConsoleBoostStore.On,"repair performance on DC without dropping boost");
            for(int i=0;i<=5;i++){heat.Observe(new GameMetrics{Temp=83,Poll=14+i},null,14+i);Step(1);}
            Check(appliedStage==Stage.Protect && PowerPolicy.ac.SequenceEqual(new uint[]{1600,2600}) && PowerPolicy.dc.SequenceEqual(PowerPolicy.ac) && ConsoleBoostStore.On,"thermal protection with boost still on");
            heat.Observe(new GameMetrics{Temp=79,Poll=20},null,20);Step(1);
            Check(appliedStage==Stage.Cool && PowerPolicy.ac[1]==2800,"recovery from protect");
            heat.Observe(new GameMetrics{Temp=74,Poll=21},null,21);Step(1);Check(Smart(),"recovery to normal from protect");
            ConsoleBoostStore.Busy=true;PowerPolicy.ac[0]=0;Step(3);
            Check(attempts==1 && policy.Pending,"transient SQLite failure retried");Step(4);Check(attempts==1,"five second backoff");
            Step(1);Step(5);Check(attempts==3,"three attempts");ConsoleBoostStore.Busy=false;Step(19);Check(attempts==3,"twenty second backoff");
            Step(1);Check(Smart(),"recovered after backoff");
            GameScan.Current=Match.Unknown;Step(10);Check(Smart(),"path unavailable holds");
            GameScan.Current=Match.NotRunning;Step(1);Step(2);Check(Smart(),"exit debounce");
            Step(1);Check(!ConsoleBoostStore.On && !policy.Pending && PowerPolicy.modePair.All(x=>x==0) && PowerPolicy.ac.All(x=>x==0),"OFF and original limits restored after 3s");
            GameScan.Current=Match.Running;var g=settings.Adaptive[0];
            g.Preview=true;Step(3);Check(!policy.Pending,"SIM cannot start CPU");
            g.Preview=false;Step(3);Check(Smart(),"standalone Smart");
            Console.WriteLine(count+" CPU replay checks passed.");
        }
        static void Main(){new Form().Run();}
    }
}
