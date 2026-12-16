using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

using Microsoft.Win32;
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: System.Reflection.AssemblyVersion("0.7.2.2")]

namespace OXP3Boost
{
    // Preserve older settings when loading a v0.3.x installation.
    public sealed class Anchor
    {
        public string Exe = "", ClassName = "", Fingerprint = "";
        public int X, Y, Width, Height;
    }

    public sealed class Settings
    {
        public List<string> Games = new List<string>();
        public List<GamePower> Adaptive = new List<GamePower>();
        public List<string> FullGames = new List<string>();
        public Anchor Opener, Panel;
        public string OnFingerprint = "";
        public bool Enabled, PendingOff;
        public bool StartAtLogin, BlackTheme;
        public long Generation;


    }

    internal static class Paths
    {
        internal static readonly string DirectoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OXP3Boost-v0.7.0");
        internal static readonly string ConfigPath = Path.Combine(DirectoryPath, "settings.xml");
        internal static readonly string LogPath = Path.Combine(DirectoryPath, "actions.log");
        private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(Settings));

        internal static readonly string Recovery=Path.Combine(DirectoryPath,"settings.recovery.xml");
        internal static bool Pending;
        static DateTime retryAt;
        static int delay;
        static Settings ReadSettings(string path){
            using(var stream=File.OpenRead(path))return (Settings)Serializer.Deserialize(stream);
        }
        internal static Settings Load()
        {
            if(File.Exists(Recovery)){
                Settings primary=null,backup=null;
                try{if(File.Exists(ConfigPath))primary=ReadSettings(ConfigPath);}catch{}
                try{backup=ReadSettings(Recovery);}catch{}
                if(backup!=null && (primary==null || backup.Generation>primary.Generation)){
                    Pending=true;return backup;
                }
                if(primary!=null)return primary;
                throw new IOException("SETTINGS RECOVERY");
            }
            if (!File.Exists(ConfigPath)) {
                string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string old=Path.Combine(local,"OXP3Boost","settings.xml");
                foreach(var name in new[]{"OXP3Boost-TEST16","OXP3Boost-TEST15","OXP3Boost-TEST14","OXP3Boost-TEST13","OXP3Boost-TEST12","OXP3Boost-TEST11","OXP3Boost-TEST10","OXP3Boost-TEST09","OXP3Boost-TEST08","OXP3Boost-TEST07","OXP3Boost-TEST06","OXP3Boost-TEST05","OXP3Boost-TEST04","OXP3Boost-TEST03","OXP3Boost-TEST02","OXP3Boost-TEST01"}){
                    var priorDir=Path.Combine(local,name);
                    if(File.Exists(Path.Combine(priorDir,"cpu-restore.xml")))throw new IOException(name+" · CPU RESTORE PENDING");
                    if(File.Exists(Path.Combine(priorDir,"tdp-restore.txt")))throw new IOException(name+" · TDP RESTORE PENDING");
                    var path=Path.Combine(priorDir,"settings.xml");
                    if(File.Exists(path)){old=path;break;}
                }
                var initial=new Settings{StartAtLogin=false};
                if(File.Exists(old))using(var stream=File.OpenRead(old)){
                    var prior=(Settings)Serializer.Deserialize(stream);
                    if(prior.PendingOff)throw new IOException("TEST16 / TEST15 / TEST14 / TEST13 / TEST12 / TEST11 / TEST10 / TEST09 / TEST08 / TEST07 / TEST06 / TEST05 / TEST04 / TEST03 / TEST02 / TEST01 / v0.6.4 · OFF pending");
                    initial.Games=prior.Games;initial.Enabled=prior.Enabled;initial.BlackTheme=prior.BlackTheme;
                    initial.Adaptive=prior.Adaptive.Where(g=>g!=null && g.Preview && initial.Games.Contains(g.File,StringComparer.OrdinalIgnoreCase)).ToList();
                    Save(initial);
                }
                return initial;
            }
            using (var stream = File.OpenRead(ConfigPath)) return (Settings)Serializer.Deserialize(stream);
        }

        static void ReplaceSettings(string path,Settings data){
            string temp=path+".new";
            using(var stream=File.Create(temp)){Serializer.Serialize(stream,data);stream.Flush(true);}
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
        internal static void Save(Settings data){
            Directory.CreateDirectory(DirectoryPath);
            data.Generation=Math.Max(data.Generation+1,DateTime.UtcNow.Ticks);
            try{
                ReplaceSettings(ConfigPath,data);
                Pending=false;delay=0;
                try{File.Delete(Recovery);}catch{}
            }catch(Exception e){
                if(!(e is IOException || e is UnauthorizedAccessException))throw;
                Pending=true;delay=delay==0?3:Math.Min(60,delay*2);
                retryAt=DateTime.UtcNow.AddSeconds(delay);
                ReplaceSettings(Recovery,data);
                Log("SETTINGS RECOVERY SAVED · "+e.GetType().Name);
            }
        }
        internal static bool Retry(Settings data,bool force=false){
            if(!Pending || (!force && DateTime.UtcNow<retryAt))return false;
            try{Save(data);return true;}
            catch{Pending=true;retryAt=DateTime.UtcNow.AddSeconds(30);return false;}
        }

        internal static void Log(string line)
        {
            try {
                Directory.CreateDirectory(DirectoryPath);
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 250000) {
                    var old = LogPath + ".old";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(LogPath, old);
                }
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine, Encoding.UTF8);
            } catch { }
        }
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

    internal static class Native
    {
        internal delegate bool EnumCallback(IntPtr hwnd, IntPtr data);

        [DllImport("user32")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(IntPtr wnd, out uint pid);
        [DllImport("user32", CharSet=CharSet.Unicode)] private static extern int GetClassName(IntPtr wnd, StringBuilder name, int cap);
        [DllImport("user32")] internal static extern bool EnumWindows(EnumCallback cb, IntPtr data);
        [DllImport("user32")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] internal static extern bool IsWindowVisible(IntPtr wnd);
        [DllImport("user32")] internal static extern bool ShowWindow(IntPtr wnd, int command);
        [DllImport("kernel32", SetLastError=true)] private static extern IntPtr OpenProcess(uint mask, bool inherit, uint pid);
        [DllImport("kernel32")] private static extern bool CloseHandle(IntPtr ptr);
        [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)]
        private static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder file, ref uint length);

        internal static string Class(IntPtr wnd)
        {
            var b = new StringBuilder(256);
            return GetClassName(wnd, b, b.Capacity) > 0 ? b.ToString() : "";
        }

        internal static string Image(uint pid){int error;return Image(pid,out error);}
        internal static string Image(uint pid,out int error)
        {
            error=0;
            IntPtr handle = OpenProcess(0x1000, false, pid);
            if(handle==IntPtr.Zero){error=Marshal.GetLastWin32Error();return null;}
            try {
                var b = new StringBuilder(512);
                uint len = (uint)b.Capacity;
                if(QueryFullProcessImageName(handle,0,b,ref len))return b.ToString();
                error=Marshal.GetLastWin32Error();if(error!=122)return null;
                b=new StringBuilder(32768);len=(uint)b.Capacity;
                if(QueryFullProcessImageName(handle,0,b,ref len)){error=0;return b.ToString();}
                error=Marshal.GetLastWin32Error();return null;
            } finally { CloseHandle(handle); }
        }

        internal static bool Same(string a, string b)
        {
            return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

    }

    internal static class Processes
    {
        internal static Match Find(string[] paths)
        {
            bool unknown = false;
            foreach (var group in paths.GroupBy(p => Path.GetFileNameWithoutExtension(p), StringComparer.OrdinalIgnoreCase))
            {
                Process[] processes = Process.GetProcessesByName(group.Key);
                try
                {
                    foreach (Process proc in processes)
                    {
                        string image = Native.Image((uint)proc.Id);
                        if (image == null)
                        {
                            try { if (!proc.HasExited) unknown = true; }
                            catch { unknown = true; }
                        }
                        else if (group.Any(p => Native.Same(p, image))) return Match.Running;
                    }
                }
                finally { foreach (var p in processes) p.Dispose(); }
            }
            return unknown ? Match.Unknown : Match.NotRunning;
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

    public sealed class BoostLedger
    {
        public bool VendorPending;
        public List<PlanRecord> Plans = new List<PlanRecord>();
        private static string FileName { get { return Path.Combine(Paths.DirectoryPath,"boost-policy.xml"); } }
        private static readonly XmlSerializer LedgerXml=new XmlSerializer(typeof(BoostLedger));
        internal static BoostLedger Load()
        {
            if(!File.Exists(FileName))return new BoostLedger();
            using(var f=File.OpenRead(FileName))return (BoostLedger)LedgerXml.Deserialize(f);
        }
        internal void Save()
        {
            Directory.CreateDirectory(Paths.DirectoryPath);
            string tmp=FileName+".new";
            using(var f=File.Create(tmp))LedgerXml.Serialize(f,this);
            if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
        }
        internal PlanRecord For(Guid id)
        {
            var r=Plans.FirstOrDefault(p=>p.Id==id.ToString());
            if(r==null){r=new PlanRecord{Id=id.ToString()};Plans.Add(r);}
            return r;
        }
    }

    internal static partial class PowerPolicy
    {
        private static Guid group=new Guid("54533251-82be-4824-96c1-47b60b740d00");
        private static Guid boost=new Guid("be337238-0d82-4146-a960-4f3749d470c7");
        [DllImport("powrprof.dll")]private static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr id);
        [DllImport("kernel32.dll")]private static extern IntPtr LocalFree(IntPtr p);
        [DllImport("powrprof.dll")]private static extern uint PowerSetActiveScheme(IntPtr root,ref Guid id);
        [DllImport("powrprof.dll")]private static extern uint PowerReadACValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid opt,out uint v);
        [DllImport("powrprof.dll")]private static extern uint PowerReadDCValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid opt,out uint v);
        [DllImport("powrprof.dll")]private static extern uint PowerWriteACValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid opt,uint v);
        [DllImport("powrprof.dll")]private static extern uint PowerWriteDCValueIndex(IntPtr root,ref Guid id,ref Guid sub,ref Guid opt,uint v);
        private static void Check(uint code)
        {
            if(code!=0)throw new System.ComponentModel.Win32Exception((int)code,AppLang.T(75,"Windows 전원 정책 오류 ")+code);
        }
        internal static Guid Active()
        {
            IntPtr p;Check(PowerGetActiveScheme(IntPtr.Zero,out p));
            try{return (Guid)Marshal.PtrToStructure(p,typeof(Guid));}finally{LocalFree(p);}
        }
        internal static Guid TryActive()
        {
            try { return Active(); } catch (System.ComponentModel.Win32Exception) { return Guid.Empty; }
        }
        internal static uint[] Read(Guid id)
        {
            uint ac,dc;
            Check(PowerReadACValueIndex(IntPtr.Zero,ref id,ref group,ref boost,out ac));
            Check(PowerReadDCValueIndex(IntPtr.Zero,ref id,ref group,ref boost,out dc));
            return new[]{ac,dc};
        }
        internal static uint Mode(bool on) { return on ? 2u : 0u; }
        internal static bool HasPlan(Guid id)
        {
            using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\"+id))
                return key!=null;
        }
        internal static string Describe()
        {
            var values=Read(Active());
            return AppLang.T(76,"Windows 정책 · 어댑터 ")+(values[0]==0?"OFF":"ON")+AppLang.T(77," / 배터리 ")+(values[1]==0?"OFF":"ON");
        }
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

    internal static class Instance
    {
        internal const int Version = 715;
        internal static readonly int Query = RegisterWindowMessage("OXP3Boost.Instance.Version");
        internal static readonly int Show = RegisterWindowMessage("OXP3Boost.Instance.Show");
        internal static readonly int Upgrade = RegisterWindowMessage("OXP3Boost.Instance.Upgrade");
        [DllImport("user32", CharSet=CharSet.Unicode)] private static extern int RegisterWindowMessage(string name);
        [DllImport("user32", SetLastError=true)] private static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
        [DllImport("user32", SetLastError=true)] private static extern bool PostThreadMessage(uint tid,int msg,IntPtr wp,IntPtr lp);
        [DllImport("user32")] private static extern bool AllowSetForegroundWindow(uint pid);
        [DllImport("user32",CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr w,StringBuilder text,int length);

        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "OXP3GameCPUBoost";

        internal static bool IsOwnRun(string command, string installed, string root)
        {
            if (Native.Same(command, "\"" + installed + "\" --login")) return true;
            return PreviousVersions.Any(v => Native.Same(command,
                "\"" + Path.Combine(root,"v"+v,"OXP3Boost-v"+v+".exe") + "\" --login"));
        }

        private static void UpdateRun(bool fallback)
        {
            string path = Application.ExecutablePath;
            using (var key = Registry.CurrentUser.CreateSubKey(RunPath)) {
                object cmd = key.GetValue(RunName);
                if (cmd != null && !IsOwnRun(cmd as string, path, Paths.DirectoryPath)) {
                    if (fallback) throw new IOException(AppLang.T(85,"다른 시작 항목과 이름이 같습니다."));
                    return;
                }
                if (fallback) key.SetValue(RunName, "\"" + path + "\" --login");
                else if (cmd != null) key.DeleteValue(RunName, false);
            }
        }

        internal static string Startup(bool enabled)
        {
            LoginTask.Configure(LoginTask.Installed,enabled);
            if(LoginTask.Registered()!=enabled)throw new IOException("v0.7.2 · Task Scheduler");
            return enabled?AppLang.T(89,"로그인 예약 확인")+" · ADMIN":AppLang.T(90,"자동 시작 꺼짐");
        }
        internal static string CheckStartup(bool enabled){
            try{
                if(LoginTask.Registered()!=enabled)return AppLang.T(91,"시작 설정 확인 실패");
                return enabled?AppLang.T(89,"로그인 예약 확인")+" · ADMIN":AppLang.T(90,"자동 시작 꺼짐");
            }catch{return AppLang.T(91,"시작 설정 확인 실패");}
        }

        internal static void AddStartMenuShortcut()
        {
            try
            {
                string folder = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string path = Path.Combine(folder, "OXP3 CPU Boost.lnk");
                Type type = Type.GetTypeFromProgID("WScript.Shell", true);
                object shell = Activator.CreateInstance(type);
                object link = type.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { path });
                try
                {
                    Type l = link.GetType();
                    l.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { Application.ExecutablePath });
                    l.InvokeMember("Arguments", System.Reflection.BindingFlags.SetProperty, null, link, new object[] { "" });
                    l.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, link, null);
                }
                finally { Marshal.FinalReleaseComObject(link); Marshal.FinalReleaseComObject(shell); }
            }
            catch (Exception e) { Paths.Log(AppLang.T(92,"시작 메뉴 바로가기: ") + e.Message); }
        }

        internal static bool Own(Mutex gate, int ms)
        {
            try { return gate.WaitOne(ms); } catch (AbandonedMutexException) { return true; }
        }

        private const string ShowSignal = @"Local\OXP3Boost.Show.v0.7.0";
        internal static EventWaitHandle OpenSignal()
        {
            return new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignal);
        }

        internal static void RegisterInstallation()
        {
            var config = Paths.Load();
            Startup(config.StartAtLogin);
            AddStartMenuShortcut();
        }

        private static bool Defer(string cause)
        {
            Paths.Log(AppLang.T(93,"인계 보류: ") + cause);
            // Keep unattended startup silent. The current install will retry at the next login if enabled.
            Startup(Paths.Load().StartAtLogin);
            return false;
        }

        internal static IntPtr SettingsWindow(string installed)
        {
            IntPtr found = IntPtr.Zero;
            Native.EnumWindows((window, data) => {
                if (!Native.Class(window).StartsWith("WindowsForms10.")) return true;
                var title = new StringBuilder(100);
                GetWindowText(window, title, title.Capacity);
                if (title.ToString() != "OXP3 CPU Boost") return true;
                uint owner;
                Native.GetWindowThreadProcessId(window, out owner);
                if (!Native.Same(Native.Image(owner), installed)) return true;
                found = window;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        internal static bool SignalExisting(bool login, string installed)
        {
            try {
                using (var signal = EventWaitHandle.OpenExisting(ShowSignal)) {
                    if (login) return true;
                    IntPtr window = SettingsWindow(installed);
                    if (window != IntPtr.Zero) {
                        uint owner;
                        Native.GetWindowThreadProcessId(window, out owner);
                        AllowSetForegroundWindow(owner);
                        // The signal authorizes one open. A message is only a wake-up.
                        // If the window is dismissed, a late message cannot reopen it.
                        signal.Set();
                        PostMessage(window, Show, IntPtr.Zero, IntPtr.Zero);
                        return true;
                    }
                    signal.Set();
                    return true;
                }
            } catch (WaitHandleCannotBeOpenedException) { return false; }
              catch (UnauthorizedAccessException) { return false; }
        }

        private sealed class Previous
        {
            internal string Image;
            internal int Pid;
            internal uint ThreadId;
            internal IntPtr Window;
            internal bool Legacy;
        }

        private static readonly string[] PreviousVersions = {
            "0.1.0", "0.2.0", "0.2.1", "0.2.2", "0.3.0", "0.3.1", "0.4.0", "0.5.0", "0.5.1", "0.5.2", "0.5.3", "0.5.4", "0.5.5", "0.5.6", "0.5.7", "0.6.0", "0.6.1", "0.6.2"
        };

        internal static bool IsLegacyUpdate(string command, string root)
        {
            if (String.IsNullOrEmpty(command)) return false;
            return PreviousVersions.Any(v => Native.Same(command,
                "\"" + Path.Combine(root, "v"+v, "OXP3Boost-v"+v+".exe") + "\""));
        }

        internal static void RetireOldUpdate()
        {
            // Only remove the precise RunOnce command generated by a previous installed release.
            using (var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\RunOnce", true)) {
                const string value="OXP3BoostFinishUpdate";
                if (key!=null && IsLegacyUpdate(key.GetValue(value) as string, Paths.DirectoryPath))
                    key.DeleteValue(value, false);
            }
        }

        private static Previous FindPrevious()
        {
            Previous found = null;
            int session = Process.GetCurrentProcess().SessionId;
            foreach (var version in PreviousVersions)
            {
                string name = "OXP3Boost-v" + version;
                foreach (var process in Process.GetProcessesByName(name))
                {
                    using (process) {
                        try {
                            if (process.SessionId != session) continue;
                            int pid = process.Id;
                            string path = Native.Image((uint)pid);
                            if (String.IsNullOrEmpty(path) || !Native.Same(Path.GetFileName(path), name + ".exe")) continue;
                            bool legacy = version == "0.1.0";
                            if (!legacy && !Native.Same(path, Path.Combine(Paths.DirectoryPath, "v" + version, name + ".exe"))) continue;
                            var item = new Previous { Image = path, Pid = pid, Legacy = legacy };
                            Native.EnumWindows((w,d) => {
                                uint owner;
                                uint tid = Native.GetWindowThreadProcessId(w, out owner);
                                if (owner != (uint)pid || !Native.Class(w).StartsWith("WindowsForms10.")) return true;
                                var title = new StringBuilder(100);
                                GetWindowText(w,title,title.Capacity);
                                if (title.ToString() != "OXP3 CPU Boost") return true;
                                item.Window = w; item.ThreadId = tid;
                                return false;
                            }, IntPtr.Zero);
                            if (item.Window != IntPtr.Zero) return item;
                            if (legacy)
                            {
                                string folder = Path.GetDirectoryName(path);
                                string startup = Path.Combine(folder, "START.cmd");
                                if (!File.Exists(Path.Combine(folder, "OXP3Boost.cs")) || !File.Exists(startup)) continue;
                                try {
                                    if (File.ReadAllText(startup).IndexOf("OXP3Boost-v0.1.0.exe", StringComparison.OrdinalIgnoreCase) < 0) continue;
                                } catch (IOException) { continue; }
                                  catch (UnauthorizedAccessException) { continue; }
                            }
                            found = item;
                        } catch (InvalidOperationException) { }
                    }
                }
            }
            return found;
        }

        internal static bool TakeOrShow(Mutex gate, bool login)
        {
            if (Own(gate, 0)) return true;
            Previous old = null;
            for (int i = 0; i < 25; i++) {
                if (SignalExisting(login, Application.ExecutablePath)) return false;
                if (Own(gate,120)) return true;
                if (old == null) old = FindPrevious();
                if (old != null) break;
            }
            if (old == null) return Defer(AppLang.T(94,"현재 세션의 이전 감시 프로그램을 식별할 수 없습니다."));

            if (Processes.Find(Paths.Load().Games.ToArray()) != Match.NotRunning) {
                var config = Paths.Load();
                Startup(config.StartAtLogin);
                Paths.Log(AppLang.T(95,"등록 게임 실행 중 · 이전 감시기 인계는 게임 종료 후 새 EXE 재실행 또는 다음 로그인에서 진행"));
                return false;
            }
            Paths.Log(AppLang.T(96,"이전 버전 전환 요청: ") + Path.GetFileName(old.Image) + " PID " + old.Pid);
            if (old.Window != IntPtr.Zero)
            {
                if (old.Legacy) PostThreadMessage(old.ThreadId,0x12,IntPtr.Zero,IntPtr.Zero);
                else PostMessage(old.Window,Upgrade,new IntPtr(Version),IntPtr.Zero);
            }
            if (Own(gate, 9000)) return true;
            if (SignalExisting(login, Application.ExecutablePath)) return false;
            if (login) return Defer(AppLang.T(97,"이전 감시 프로그램이 실행 중입니다."));
            return Defer(AppLang.T(98,"이전 감시 프로그램이 아직 정상 종료되지 않았습니다."));

        }

    }

    internal sealed partial class MainWindow : Form
    {
        private readonly Settings settings;
        private readonly WatchPolicy policy;
        private readonly EventWaitHandle showSignal = Instance.OpenSignal();
        private readonly ListBox games = new ListBox();
        private readonly Label summary = new Label(), notice = new Label();
        private readonly Button add = new Touch(), remove = new Touch(), history = new Touch(),
            enable = new Touch();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();
        private bool busy, exiting;
        private int attempts;
        private Profile? attemptedTarget;
        
        private string testedPolicy;
        private bool targetVerified;
        private Guid lastPlan;private DateTime nextPlanCheck;
        private DateTime nextAttempt;
        private Match lastMatch = Match.NotRunning;

        private bool handover, settingsOpen, exitRequested, exitDialog;
        private readonly ExitWhenIdle exitPolicy = new ExitWhenIdle();
        private uint lastForegroundPid;
        private bool observedIdle;

        private readonly string launchInfo;
        private string startupInfo;
        private readonly CheckBox startup = new CheckBox { Dock = DockStyle.Fill };
        private bool changingStartup;

        private void UpdateStartupDisplay(string info)
        {
            startupInfo = info;
            startup.Text = WindowsStartLabel() + Environment.NewLine + info;
            PaintStartup();
        }

        private void ChangeStartup(object sender, EventArgs args)
        {
            if (changingStartup) return;
            changingStartup = true;
            bool prior = settings.StartAtLogin;
            try {
                if(!Device.Admin()){
                    startup.Checked=prior;
                    MessageBox.Show(this,L("트레이에서 앱을 종료하고 바탕화면의 OXP3 Smart Boost를 관리자 권한으로 실행하세요.|Exit from the tray and run the desktop shortcut as administrator.|トレイで終了してショートカットを管理者として起動してください。|从托盘退出后，以管理员身份运行桌面快捷方式。|Cierre desde la bandeja y abra el acceso directo como administrador.|Saia pela bandeja e execute o atalho como administrador.|Über das Tray beenden und die Verknüpfung als Administrator starten.|Quittez depuis la zone de notification et lancez le raccourci en administrateur."),WindowsStartLabel());
                    return;
                }
                if(startup.Checked && MessageBox.Show(this,
                    L("Windows 로그인 시 관리자 권한으로 자동 실행할까요? 기존 구버전의 자동 실행 작업은 이 기능을 끌 때까지 일시 중지됩니다.|Start as administrator at sign-in? Older startup tasks will pause until you turn this off.|ログイン時に管理者として起動しますか？無効にするまで旧版のタスクは停止します。|登录时以管理员身份启动？关闭此选项前将暂停旧版启动任务。|¿Iniciar como administrador al entrar? Se pausarán las tareas anteriores hasta desactivar esta opción.|Iniciar como administrador ao entrar? Tarefas antigas ficarão pausadas até desativar esta opção.|Bei Anmeldung als Administrator starten? Frühere Aufgaben bleiben bis zum Abschalten pausiert.|Démarrer en administrateur à la connexion ? Les anciennes tâches seront suspendues jusqu’à la désactivation."),
                    "Smart Boost v0.7.2",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){startup.Checked=prior;return;}
                string info = Instance.Startup(startup.Checked);
                settings.StartAtLogin = startup.Checked;BootLog.Add("LOGIN SET",0,"",startup.Checked?"ON":"OFF");
                Paths.Save(settings);
                UpdateStartupDisplay(info);
                EventLine(info);
                Say(info);
            } catch (Exception ex) {
                try{prior=LoginTask.Registered();}catch{}
                settings.StartAtLogin = prior;
                startup.Checked = prior;
                UpdateStartupDisplay(Instance.CheckStartup(settings.StartAtLogin));
                ShowError(ex);
            } finally { changingStartup = false; }
        }

        internal MainWindow(Settings data, string origin, string registration)
        {
            settingsOpen=origin!="LOGIN"; settings = data;Dark=data.BlackTheme;
            launchInfo = origin;
            policy = new WatchPolicy(data.PendingOff);
            Text = "OXP3 Smart Boost 0.7.2";
            try{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;}catch{Icon=SystemIcons.Application;}
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(680, 388);
            MinimumSize = new Size(650, 410);
            AutoScaleMode = AutoScaleMode.Dpi;

            summary.Dock = DockStyle.Fill;
            summary.TextAlign = ContentAlignment.MiddleLeft;
            games.Dock = DockStyle.Fill;
            games.HorizontalScrollbar = false;
            games.IntegralHeight = false;
            games.Font = new Font("Segoe UI", 11F);
            games.DrawMode=DrawMode.OwnerDrawFixed;
            games.DrawItem+=DrawGameRow;
            games.FontChanged+=delegate{MeasureRows();};
            games.HandleCreated+=delegate{MeasureRows();};
            games.SelectionMode = SelectionMode.One;
            games.SelectedIndexChanged += delegate { if(!reloading)ChooseProfile(); };
            notice.Dock = DockStyle.Fill;
            notice.TextAlign = ContentAlignment.MiddleLeft;

            SetButton(add, AppLang.T(103,"실행 중인 게임 등록"), delegate { EditList(PickGame); });
            SetButton(remove, AppLang.T(104,"선택 삭제"), delegate { ConfirmRemoval(); });
            SetButton(history, AppLang.T(32,"코어 클럭 · 진단"), async delegate { await OpenDiagnostics(); });
            SetButton(enable, AppLang.T(107,"자동 감시 시작"), delegate { ToggleWatcher(); });
            var minimize = new Touch();
            SetButton(minimize, AppLang.T(65,"창 숨기기"), (s, e) => HideSettings());

            startup.Checked = data.StartAtLogin;
            UpdateStartupDisplay(registration);
            startup.CheckedChanged += ChangeStartup;
            var quit = new Touch();
            SetButton(quit, AppLang.T(108,"앱 종료"), delegate { ExitUtility(); });
            BuildTouchLayout(startup,minimize,quit);
            Shown+=delegate{DrawButtons();};
            ApplyTheme();

            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(AppLang.T(109,"설정 열기"), null, delegate { ShowSettings(); });
            trayMenu.Items.Add(AppLang.T(110,"로그 열기"), null, delegate { OpenLog(); });
            trayMenu.Items.Add(AppLang.T(111,"종료"), null, delegate { ExitUtility(); });
            tray.ContextMenuStrip = trayMenu;
            tray.Icon = Icon;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowSettings(); };
            poll.Interval = 800;
            poll.Tick += async delegate { UsageLog.Poll();if(Paths.Pending)Paths.Retry(settings);ConsumeOpenRequest(); await CheckGames(); };
            
            poll.Start();
            Paths.Log("v0.7.2 " + launchInfo + " · " + startupInfo + " · " +
                (settings.Enabled ? AppLang.T(112,"감시 중") : AppLang.T(113,"감시 꺼짐")) + AppLang.T(114," · 등록 ") + settings.Games.Count);
            EventLine(launchInfo + " · " + startupInfo);
            try{
                using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent()){
                    bool elevated=new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                    BootLog.Add("APP",0,"",elevated?"ADMIN":"STANDARD");
                    adminMissing=!elevated;
                    if(!elevated)EventLine("CPU · ADMIN REQUIRED");
                }
            }catch{}

            ReloadList();
            if (settings.PendingOff) Say(AppLang.T(115,"이전 세션의 OFF 예약을 확인합니다."));
            else if (settings.Enabled) Say(AppLang.T(112,"감시 중")+"  ·  "+EditLabel());
            else Say(settings.Games.Count == 0 ? AppLang.T(117,"게임 EXE를 등록한 뒤 자동 감시 시작을 누르세요.") : AppLang.T(118,"자동 감시 시작을 누르세요."));
        }

        private static void SetButton(Button button, string text, EventHandler action)
        {
            button.Text = text;
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.Height = 30;
            button.Padding = new Padding(6, 2, 6, 2);
            button.Click += action;
        }

        private void DrawButtons()
        {
            bool editable = !runningSession && !testActive && !policy.Pending && !busy && !handover && !exitRequested;
            add.Enabled = browse.Enabled = editable && !testActive;
            cycle.Enabled = !testActive && !busy;
            remove.Enabled = editable && games.SelectedIndex >= 0;

            cycle.Text=AppLang.T(120,"간편 테스트 · ")+"CPU";
            history.Enabled = true;
            enable.Enabled = !testActive && !busy && (settings.Enabled || (settings.Games.Count > 0));

            string state = settings.Enabled ? AppLang.T(112,"감시 중") : AppLang.T(113,"감시 꺼짐");
            summary.Text = launchInfo + "   ·   " + state + AppLang.T(122,"   ·   등록 ") +
                settings.Games.Count + AppLang.T(123,"개") + (policy.Pending ? "   ·   "+(targetVerified && attemptedTarget.HasValue ? attemptedTarget.Value.ToString()+HeatBadge() : AppLang.T(124,"전환 확인 중")) : "");
            tray.Text = "OXP3 CPU Boost — " + state;
            summary.ForeColor=Ink;
            DrawHome(editable);
        }

        private void Say(string text)
        {
            notice.Text = text;
            DrawButtons();
        }

        private void ReloadList(int select=0)
        {
            reloading=true;games.BeginUpdate();
            try
            {
                games.Items.Clear();
                foreach (var file in settings.Games)
                    games.Items.Add(MenuRow(file));
                MeasureRows();
                if(games.Items.Count>0)games.SelectedIndex=Math.Max(0,Math.Min(select,games.Items.Count-1));
            }
            finally { games.EndUpdate();reloading=false; }
            
            DrawButtons();
        }

        // Keep the top-level HWND for update handover, even when the settings
        // window is absent from the taskbar. Never make it visible on login.
        protected override void SetVisibleCore(bool value)
        {
            if (value && !settingsOpen) {
                if (!IsHandleCreated) CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        private FormWindowState restoreState = FormWindowState.Maximized;

        private void HideSettings()
        {
            settingsOpen = false;
            if (!exiting) showSignal.Reset();
            Hide();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState != FormWindowState.Minimized) restoreState = WindowState;
            else if (settingsOpen && !exiting) HideSettings();
        }

        private void ConsumeOpenRequest()
        {
            if (!exiting && !IsDisposed && showSignal.WaitOne(0)) ShowSettings();
        }

        private void ShowSettings()
        {
            if (exiting || IsDisposed) return;
            if (exitRequested) { exitRequested = false; exitPolicy.Reset(); Say(L("종료 예약을 취소했습니다.|Exit canceled.|終了をキャンセルしました。|已取消退出。|Salida cancelada.|Saída cancelada.|Beenden abgebrochen.|Fermeture annulée.")); }
            settingsOpen = true;
            if (WindowState == FormWindowState.Minimized) WindowState = restoreState;
            if (!Visible) {Show();DrawButtons();}
            else Native.ShowWindow(Handle, 5);
        }

        // Title-bar minimize, Alt+Space minimize, and shell restore commands.
        private const int WM_SYSCOMMAND = 0x0112, WM_WINDOWPOSCHANGED = 0x0047;
        private const int SC_MINIMIZE = 0xF020, SC_MAXIMIZE = 0xF030, SC_RESTORE = 0xF120;

        private void ShowError(Exception e)
        {
            Paths.Log(AppLang.T(125,"오류: ") + e.GetType().Name + " — " + e.Message);
            Say(e.Message);
        }

        private void OpenLog()
        {
            try
            {
                if (!File.Exists(Paths.LogPath)) Paths.Log(AppLang.T(126,"로그를 열었습니다."));
                Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"), "\"" + Paths.LogPath + "\"");
            }
            catch (Exception e) { ShowError(e); }
        }

        private void EditList(Action update)
        {
            if (busy || runningSession || policy.Pending || exiting || testActive || handover) return;
            busy=true;
            try { update(); }
            finally { busy=false; DrawButtons(); }
        }

        private void AddGame()
        {
            using (var dialog = new OpenFileDialog { Filter = AppLang.T(127,"게임 실행 파일 (*.exe)|*.exe"), Multiselect = true, CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var saved = new List<string>(settings.Games);
                try
                {
                    foreach (string source in dialog.FileNames)
                    {
                        string file = Path.GetFullPath(source);
                        if (!Native.Same(Path.GetExtension(file), ".exe")) continue;
                        if (!settings.Games.Any(p => Native.Same(p, file))) settings.Games.Add(file);
                    }
                    Paths.Save(settings);
                    ReloadList(settings.Games.FindIndex(p=>Native.Same(p,dialog.FileNames.Last())));
                    Say(AppLang.T(112,"감시 중")+"  ·  "+EditLabel());
                }
                catch (Exception e) { settings.Games = saved; ReloadList(); ShowError(e); }
            }
        }

        private void RemoveGame()
        {
            int selected = games.SelectedIndex;
            if (selected < 0) return;
            string original = settings.Games[selected];
            bool full=Profiles.IsFull(settings,original);
            Profiles.Choose(settings,original,false);
            settings.Games.RemoveAt(selected);
            var previousProfiles=settings.Adaptive;
            settings.Adaptive=previousProfiles.Where(g=>!Native.Same(g.File,original)).ToList();
            bool prior=settings.Enabled;
            if(settings.Games.Count==0)settings.Enabled=false;
            try { Paths.Save(settings); ReloadList(selected); Say(AppLang.T(129,"선택한 등록을 삭제했습니다.")); }
            catch (Exception e) { settings.Enabled=prior; settings.Adaptive=previousProfiles; settings.Games.Insert(selected, original); Profiles.Choose(settings,original,full); ReloadList(selected); ShowError(e); }
        }

        private void ToggleWatcher()
        {
            settings.Enabled = !settings.Enabled;
            try
            {
                Paths.Save(settings);

                ResetAttempts();
                Say(settings.Enabled ? AppLang.T(130,"등록한 EXE를 감시 중입니다.") :
                    policy.Pending ? AppLang.T(131,"새 게임 감시를 중지했습니다. 현재 세션 종료 뒤 OFF를 확인합니다.") : AppLang.T(132,"자동 감시를 중지했습니다."));
            }
            catch (Exception e) { settings.Enabled = !settings.Enabled; ShowError(e); }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Instance.Query) { message.Result = new IntPtr(Instance.Version); return; }
            if (message.Msg == Instance.Show) { ConsumeOpenRequest(); return; }
            if (message.Msg == WM_SYSCOMMAND && !exiting) {
                long command = message.WParam.ToInt64() & 0xFFF0;
                if (command == SC_MINIMIZE) { HideSettings(); return; }
                if (!settingsOpen && (command == SC_RESTORE || command == SC_MAXIMIZE)) return;
            }
            if (message.Msg == Instance.Upgrade && message.WParam.ToInt64() > Instance.Version) {
                handover = true;
                return;
            }
            base.WndProc(ref message);
            // Shell-driven ShowWindow can bypass SetVisibleCore. Enforce the
            // hidden state only on our own HWND, without polling for focus.
            if (message.Msg == WM_WINDOWPOSCHANGED && !settingsOpen && !exiting &&
                IsHandleCreated && !IsDisposed && Native.IsWindowVisible(Handle)) {
                if (Visible) Hide();
                if (IsHandleCreated && Native.IsWindowVisible(Handle))
                    Native.ShowWindow(Handle, 0); // SW_HIDE
            }
        }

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

        private void Report(Outcome outcome)
        {
            EventLine((outcome.Verified?AppLang.T(133,"확인  "):AppLang.T(134,"미확인  "))+outcome.Message);
            Paths.Log((outcome.Verified ? AppLang.T(135,"확인: ") : AppLang.T(136,"미확인: ")) + outcome.Message);
            Say(outcome.Message);
        }

        DateTime cpuReport;
        readonly ScanNotice scanNotice=new ScanNotice();
        string pathNotice="";
        void UpdateScan(Match current){
            var fault=GameScan.Fault;
            bool unknown=current==Match.Unknown;
            string detail=fault==null?"SCAN":fault.Detail;
            bool show=scanNotice.Observe(unknown,detail,DateTime.UtcNow);
            if(scanNotice.Transition){
                string label=unknown?"PATH PENDING":current==Match.NotRunning?"PATH ENDED":"PATH RESOLVED";
                if(!unknown)detail=scanNotice.Previous;
                EventLine(label+"  "+detail);Paths.Log(label+"  "+detail);
                BootLog.Add(label,0,"",detail);
                if(pathNotice!="" && notice.Text==pathNotice)notice.Text="";
                pathNotice="";
            }
            if(!show || pathNotice!="")return;
            string reason=fault!=null && fault.Access?
                L("실행 파일 경로 접근 거부 · 실행 권한 확인|EXE access denied · check privileges|EXE アクセス拒否 · 権限を確認|EXE 访问被拒绝 · 检查权限|Acceso al EXE denegado|Acesso ao EXE negado|EXE-Zugriff verweigert|Accès EXE refusé"):
                L("프로세스 확인 재시도 중|Checking process again|プロセスを再確認中|重新检查进程|Revisando proceso|Verificando processo|Prozessprüfung läuft|Vérification du processus");
            pathNotice=reason+"  "+detail;Say(pathNotice);
        }

        private async Task CheckGames()
        {
            if(busy || exiting || (!settings.Enabled && !policy.Pending && !testActive && !exitRequested && !handover))return;
            if(testActive && DateTime.UtcNow>=testDeadline){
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
                if ((exitRequested || handover) && exitPolicy.Ready(current, policy.Pending, testActive, DateTime.UtcNow)) {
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
                bool? next = policy.Decide(settings.Enabled || testActive, current, DateTime.UtcNow);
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
                    if(!repair && DateTime.UtcNow<nextPlanCheck)return;
                    if(!repair && await Task.Run(()=>BackgroundBoost.Matches(lastPlan,target))){
                        if(!testActive && DateTime.UtcNow>=cpuReport){
                            cpuReport=DateTime.UtcNow.AddSeconds(60);
                            BootLog.Add("CPU CHECK",gamePid,GameScan.Matched,appliedStage+" DB ON AC2 DC2 "+Temp()+" "+heat.Detail());
                        }
                        nextPlanCheck=DateTime.UtcNow.AddSeconds(8);
                        return;
                    }
                    targetVerified=false;
                    attempts=0; nextAttempt=DateTime.MinValue;
                }
                if(DateTime.UtcNow<nextAttempt) {
                    return;
                }
                ++attempts;
                nextAttempt = DateTime.UtcNow.AddSeconds(attempts>=3?20:5);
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
                    targetVerified = true;lastPlan=planAtStart;nextPlanCheck=DateTime.UtcNow.AddSeconds(8);
                    attempts=0;nextAttempt=DateTime.MinValue;
                    bool stageChanged=target==Profile.Smart && lastProfile==Profile.Smart && runningSession && appliedStage!=desired;
                    appliedStage=desired;
                    if(stageChanged){segmentCaps="";lastStage=DateTime.UtcNow;limitEvents++;}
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

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideSettings();
                return;
            }

            EndCycle();
            poll.Stop();

            StopSampling();
            showSignal.Dispose();
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosing(e);
        }

        private void RecordForeground()
        {
            // Observation only. Never activate, minimize or close the foreground process.
            uint pid;
            Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
            if(pid==lastForegroundPid && (gamePid!=0 || pid==0))return;
            lastForegroundPid = pid;
            string image = pid == 0 ? null : Native.Image(pid);
            gamePid=!String.IsNullOrEmpty(image) && settings.Games.Any(path=>
                Native.Same(image,path) && GamePower.For(settings,path).OwnsCpu)?pid:0;
        }

        private void ExitUtility()
        {
            if (exiting || exitRequested || exitDialog) return;
            bool wait=runningSession || testActive || policy.Pending || (settings.Enabled && lastMatch!=Match.NotRunning);
            if(wait){
                exitDialog=true;
                try {
                    if(MessageBox.Show(L("게임이나 테스트가 끝나고 CPU 설정이 복구되면 앱이 종료됩니다. 종료를 예약할까요?|Exit after the game or test ends and CPU settings are restored?|ゲームやテスト終了後、CPU設定を復元して終了しますか？|游戏或测试结束并恢复 CPU 设置后退出？|¿Salir tras finalizar el juego o prueba y restaurar la CPU?|Sair após o jogo ou teste e a restauração da CPU?|Nach Spiel oder Test und Wiederherstellung der CPU-Einstellungen beenden ?|Quitter après la fin du jeu ou test et le rétablissement du processeur ?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                } finally {exitDialog=false;}
                if(exiting || IsDisposed)return;
            }
            exitRequested = true;
            HideSettings();
            Paths.Log(AppLang.T(151,"앱 종료 요청 · 등록 게임 종료 및 부스트 정리 대기"));
            // The existing watcher retains sole ownership of ON/OFF and closes only its own form.
        }

    }


    internal sealed partial class MainWindow
    {
        private readonly Label events = new Label();
        private readonly Button cycle = new Touch(), browse = new Touch();
        private readonly List<string> recent=new List<string>();
        private Form processForm;
        private string testPath;
        private bool testActive;
        private DateTime testDeadline;
        private Process probe;
        private EventWaitHandle stopProbe;
        private bool testSawOn;

        private void EventLine(string text)
        {
            recent.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"  "+text);
            if(recent.Count>5)recent.RemoveAt(5);
            events.Text=String.Join(Environment.NewLine,recent.ToArray());
        }

        private void PickGame()
        {
            using(var f=new Form {Text=AppLang.T(156,"실행 중인 게임 선택"),StartPosition=FormStartPosition.CenterScreen,WindowState=FormWindowState.Maximized})
            using(var list=new ListBox {Dock=DockStyle.Fill,HorizontalScrollbar=true,Font=new Font("Segoe UI",14F)})
            {
                var paths=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                using(var me=Process.GetCurrentProcess()){
                    foreach(var proc in Process.GetProcesses())using(proc)try{
                        if(proc.Id==me.Id || proc.SessionId!=me.SessionId)continue;
                        var path=Native.Image((uint)proc.Id);
                        if(path!=null && !path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase))
                            paths.Add(path);
                    }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
                }
                foreach(var path in paths)list.Items.Add(path);
                var actions = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 68, ColumnCount = 2, RowCount = 1 };
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
                var ok = new Button { Text = AppLang.T(157,"선택한 EXE 등록"), Dock = DockStyle.Fill, Enabled = false, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = AppLang.T(158,"취소"), Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
                list.SelectedIndexChanged += delegate { ok.Enabled = list.SelectedIndex >= 0; };
                actions.Controls.Add(ok, 0, 0);
                actions.Controls.Add(cancel, 1, 0);
                f.CancelButton = cancel;
                f.Controls.Add(list);
                f.Controls.Add(actions);
                ColorTree(f,Surface);processForm = f;
                try {
                    if(f.ShowDialog(this)!=DialogResult.OK || list.SelectedItem==null)return;
                    string path=(string)list.SelectedItem;
                    if(!settings.Games.Any(x=>Native.Same(x,path))){
                        settings.Games.Add(path);
                        try{Paths.Save(settings);}catch{settings.Games.Remove(path);throw;}
                    }
                    ReloadList(settings.Games.FindIndex(p=>Native.Same(p,path)));
                    EventLine(AppLang.T(159,"게임 등록  ")+Path.GetFileName(path));
                    Say(AppLang.T(112,"감시 중")+"  ·  "+EditLabel());
                }catch(Exception e){ShowError(e);}finally{processForm=null;}
            }
        }

        private async Task InspectFse()
        {
            if(busy)return;
            busy=true;DrawButtons();
            try {
                PlanSample observed=null;
                var msg=await Task.Run(()=>{
                    string om;
                    try { om=ConsoleBoostStore.Read(ConsoleBoostStore.DefaultPath)?"ON":"OFF"; } catch(Exception e) { om=e.Message; }
                    string windows;
                    try {
                        observed=PowerPolicy.Inspect(true);
                        windows=PowerPolicy.Describe()+" · "+(observed.Drift ? string.Join(", ",observed.Differences):PowerPolicy.DescribeCaps(observed.Plan));
                    } catch(Exception e) { windows=e.Message; }
                    return AppLang.T(161,"콘솔 세부 설정 ")+om+"   |   "+windows;
                });
                if(observed!=null){
                    Track(observed);
                    if(observed.Drift)checkLimits=DateTime.MinValue;
                }
                UpdateStartupDisplay(Instance.CheckStartup(settings.StartAtLogin));
                EventLine(launchInfo + " · " + startupInfo);
            try{
                using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent()){
                    bool elevated=new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                    BootLog.Add("APP",0,"",elevated?"ADMIN":"STANDARD");
                    adminMissing=!elevated;
                    if(!elevated)EventLine("CPU · ADMIN REQUIRED");
                }
            }catch{}
                EventLine(msg);Say(msg);
            }catch(Exception e){ShowError(e);}finally{busy=false;DrawButtons();}
        }

        private async Task QuickTest()
        {
            if (testActive || busy || runningSession) return;
            try {
                Match current=Processes.Find(settings.Games.ToArray());
                if(current!=Match.NotRunning || policy.Pending){
                    await InspectFse();
                    return;
                }
                await StartCycle();
            }catch(Exception e){ShowError(e);}
        }

        private async Task StartCycle()
        {
            if(busy || runningSession || testActive || policy.Pending)return;
            try {
                if(Processes.Find(settings.Games.ToArray())!=Match.NotRunning){Say(AppLang.T(162,"등록 게임을 종료한 뒤 시험해 주세요."));return;}
                busy=true;Say(AppLang.T(163,"백그라운드 OFF 상태 확인 중"));
                var baseline=await Apply(Profile.Off,()=>Processes.Find(settings.Games.ToArray())==Match.NotRunning);
                Report(baseline);busy=false;
                if(!baseline.Verified){Say(AppLang.T(164,"OFF를 확인하지 못했습니다. 아래 기록을 확인하세요."));return;}

                var folder=Path.GetDirectoryName(Application.ExecutablePath);
                testPath=Path.Combine(folder,"OXP3Boost-GameTest.exe");
                File.Copy(Application.ExecutablePath,testPath,true);
                string id=Guid.NewGuid().ToString("N");
                stopProbe=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\OXP3Boost.Test."+id);
                probe=Process.Start(testPath,"--test-game "+id);
                testActive=true;testSawOn=false;testDeadline=DateTime.UtcNow.AddSeconds(45);
                ResetAttempts();EventLine(AppLang.T(165,"시험 프로세스 실행"));Say(AppLang.T(166,"실제 게임 감지와 동일한 경로로 ON → 종료 → OFF를 확인합니다."));
                await CheckGames();
            }catch(Exception e){EndCycle();ShowError(e);}finally{busy=false;DrawButtons();}
        }
        private void EndCycle(){
            if(stopProbe!=null){stopProbe.Set();stopProbe.Dispose();stopProbe=null;}
            if(probe!=null){probe.Dispose();probe=null;}
            testActive=false;testPath=null;
        }
    }

    internal static class SelfTest
    {
        private static void Require(bool success, string item)
        {
            if (!success) throw new InvalidOperationException("Self-test failed: " + item);
        }

        internal static void Run()
        {
            var t = new DateTime(2026, 1, 1);
            var s = new WatchPolicy(false);
            Require(s.Decide(true, Match.NotRunning, t) == null, "idle leaves OneXConsole alone");
            Require(s.Decide(false, Match.Running, t) == null, "disabled does not start a session");
            Require(s.Decide(true, Match.Running, t) == true, "registered process requests ON");
            s.Begin();
            Require(s.Decide(true, Match.NotRunning, t) == null, "brief absence is debounced");
            Require(s.Decide(true, Match.Running, t.AddSeconds(2)) == true, "second game keeps ON");
            Require(s.Decide(true, Match.NotRunning, t.AddSeconds(3)) == null, "new absence restarts debounce");
            Require(s.Decide(true, Match.Unknown, t.AddSeconds(6)) == null, "unknown process never requests OFF");
            Require(s.Decide(true, Match.NotRunning, t.AddSeconds(7)) == null, "debounce after unknown");
            Require(s.Decide(true, Match.NotRunning, t.AddSeconds(10)) == false, "last process exits -> OFF");
            s.Finish();
            Require(s.Decide(true, Match.NotRunning, t.AddSeconds(16)) == null, "OFF is not repeated at idle");
            var recovery = new WatchPolicy(true);
            Require(recovery.Decide(false, Match.NotRunning, t) == null
                && recovery.Decide(false, Match.NotRunning, t.AddSeconds(3)) == false, "persisted pending recovery");
            Require(PowerPolicy.Mode(false)==0 && PowerPolicy.Mode(true)==2, "OEM power mode mapping");
            string ownPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            Require(Processes.Find(new[] { ownPath }) == Match.Running, "exact current executable path matches");
            string wrong = Path.Combine(Path.GetTempPath(), "OXP3Boost-unregistered", Path.GetFileName(ownPath));
            Require(Processes.Find(new[] { wrong }) == Match.NotRunning, "same name in a different folder does not match");
        }
    }

    internal static class Program
    {
        [STAThread]
        internal static int Main(string[] args)
        {
            if(args.Length==2 && args[0]=="--test-game") {
                Guid token;if(!Guid.TryParseExact(args[1],"N",out token))return 2;
                try{using(var ev=EventWaitHandle.OpenExisting(@"Local\OXP3Boost.Test."+token.ToString("N")))ev.WaitOne(42000);}
                catch(WaitHandleCannotBeOpenedException){return 2;} return 0;
            }
            if (args.Any(x => x == "--self-test"))
            {
                try { SelfTest.Run(); return 0; }
                catch (Exception e) { Paths.Log(e.Message); return 2; }
            }
            bool login=args.Contains(LoginTask.Argument);
            if(login && (!Native.Same(Application.ExecutablePath,LoginTask.Installed) || !Device.Admin()))return 1;
            string origin=login?"LOGIN":"v0.7.2";
            using (var gate = new Mutex(false, "Local\\OXP3Boost-25BB67E8"))
            {

                try { if (!Instance.Own(gate,0)){
                    if(login)return 0;
                    try{using(var ev=EventWaitHandle.OpenExisting(@"Local\OXP3Boost.Show.v0.7.0")){ev.Set();return 0;}}
                    catch(WaitHandleCannotBeOpenedException){}
                    MessageBox.Show("OXP3 Smart Boost · "+MainWindow.L("실행 중인 버전을 먼저 종료하세요.|Exit the running version first.|起動中のバージョンを終了してください。|请先退出运行中的版本。|Cierra la versión activa.|Feche a versão ativa.|Aktive Version zuerst schließen.|Fermez la version active."));return 0;
                } }
                catch (Exception e) { Paths.Log(e.ToString()); return 1; }
                try
                {
                    try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (EntryPointNotFoundException) { }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    var config = Paths.Load();
                    var recovery=BoostLedger.Load();
                    config.FullGames.Clear();
                    if(!Device.Model())throw new IOException("OXP3 · ONEXPLAYER 3 only");
                    if((recovery.VendorPending || recovery.Plans.Any(r=>r.Pending || r.Caps.Count>0 || r.NeedsApply)))config.PendingOff=true;
                    string registration;
                    try{
                        config.StartAtLogin=LoginTask.Registered();
                        registration=config.StartAtLogin?AppLang.T(89,"로그인 예약 확인")+" · ADMIN":AppLang.T(90,"자동 시작 꺼짐");
                    }catch{registration=AppLang.T(91,"시작 설정 확인 실패");}
                    Directory.CreateDirectory(Paths.DirectoryPath);
                    BootLog.Add("STARTUP",0,"",origin+" "+registration);
                    UsageLog.Start();
                    try{Application.Run(new MainWindow(config, origin, registration));}finally{UsageLog.Finish();}
                    return 0;
                }
                catch (Exception e)
                {
                    Paths.Log(e.ToString());if(!login)MessageBox.Show(e.Message,"Smart Boost v0.7.2");
                    return 1;
                }
                finally { gate.ReleaseMutex(); }
            }
        }
    }
}
