using System;
using System.IO;
using System.Security.Principal;
using System.Xml;

namespace OXP3Boost
{
    // Separate from the one-shot Steam launcher. A logon task must not be tied
    // to the session ID assigned during installation or to Explorer starting.
    internal static class LoginTask
    {
        internal const string Argument = "--login-task";
        private const int Interactive = 3, AtLogon = 9, Execute = 0, CreateOrUpdate = 6;

        static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost v0.7.0");
        internal static readonly string Installed=Path.Combine(Home,"OXP3Boost.exe");
        static string Name(string sid){return "OXP3Boost-v0.7.0-Logon-"+sid;}
        static object Service(){
            dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
            service.Connect();return service;
        }
        static string Hash(string path){
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var file=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(file));
        }
        static void Copy(string source,string target){
            if(!File.Exists(target))File.Copy(source,target,false);
            if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0 || Hash(source)!=Hash(target))
                throw new IOException("v0.7.0 · Program Files · SHA256");
        }
        static void Install(){
            Directory.CreateDirectory(Home);
            if((File.GetAttributes(Home)&FileAttributes.ReparsePoint)!=0)throw new IOException("v0.7.0 · Program Files");
            Copy(System.Windows.Forms.Application.ExecutablePath,Installed);
        }
        internal static bool Registered(){
            string sid=WindowsIdentity.GetCurrent().User.Value;
            dynamic service=Service();
            dynamic existing=Lookup((object)service.GetFolder(@"\"),Name(sid));
            return existing!=null && (bool)existing.Enabled && File.Exists(Installed) && Matches((string)existing.Xml,sid,Installed);
        }
        internal static bool Legacy(string xml,string sid,string expected){
            var doc=new XmlDocument{XmlResolver=null};doc.LoadXml(xml);
            var actions=doc.GetElementsByTagName("Command");
            var args=doc.GetElementsByTagName("Arguments");
            var ids=doc.GetElementsByTagName("UserId");
            if(actions.Count!=1 || args.Count!=1 || ids.Count<1 || args[0].InnerText!=Argument ||
                !String.Equals(actions[0].InnerText,expected,StringComparison.OrdinalIgnoreCase))return false;
            foreach(XmlNode id in ids)if(!SameUser(id.InnerText,sid))return false;
            return true;
        }
        internal static void Configure(string installed,bool enabled){
            if(!Device.Admin())throw new IOException("Start-Admin.cmd");
            string sid=WindowsIdentity.GetCurrent().User.Value;
            dynamic service=Service();
            dynamic folder=service.GetFolder(@"\");
            string[] tasks={"OXP3Boost-Logon-"+sid,"OXP3Boost-TEST08-Logon-"+sid,"OXP3Boost-TEST09-Logon-"+sid,"OXP3Boost-TEST10-Logon-"+sid,"OXP3Boost-TEST11-Logon-"+sid,"OXP3Boost-TEST12-Logon-"+sid,"OXP3Boost-TEST13-Logon-"+sid,"OXP3Boost-TEST14-Logon-"+sid,"OXP3Boost-TEST15-Logon-"+sid,"OXP3Boost-TEST16-Logon-"+sid};
            string[] locations={Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OXP3Boost","v0.6.4","OXP3Boost-v0.6.4.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST08","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST09","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST10","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST11","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST12","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST13","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST14","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST15","OXP3Boost.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"OXP3 Smart Boost TEST16","OXP3Boost.exe")};
            if(enabled)Install();
            try{
                Apply((object)service,sid,Installed,enabled);
                Previous((object)folder,tasks,locations,sid,enabled);
            }catch{
                if(enabled){Apply((object)service,sid,Installed,false);Previous((object)folder,tasks,locations,sid,false);}
                throw;
            }
        }
        static void Previous(object folder,string[] tasks,string[] locations,string sid,bool suspend){
            if(!Directory.Exists(Home) || (File.GetAttributes(Home)&FileAttributes.ReparsePoint)!=0)return;
            for(int i=0;i<tasks.Length;i++){
                dynamic task=Lookup(folder,tasks[i]);string tag=Path.Combine(Home,sid+".prior"+i);
                if(task==null || !Legacy((string)task.Xml,sid,locations[i]))continue;
                if(suspend && (bool)task.Enabled){
                    if(!File.Exists(tag))using(File.Create(tag)){}
                    task.Enabled=false;if((bool)task.Enabled)throw new IOException("Prior task still enabled");
                }else if(!suspend && File.Exists(tag)){
                    task.Enabled=true;File.Delete(tag);
                }
            }
        }

        private static object Lookup(object root, string name)
        {
            try { return ((dynamic)root).GetTask(name); }
            catch (Exception ex) { if (ex.HResult == unchecked((int)0x80070002)) return null; throw; }
        }

        internal static void Apply(object service, string sid, string installed, bool enabled)
        {
            dynamic scheduler = service;
            dynamic folder = scheduler.GetFolder(@"\");
            string name = Name(sid);
            dynamic prior = Lookup((object)folder, name);
            if (!enabled) {
                if (prior != null) {
                    folder.DeleteTask(name, 0);
                    if (Lookup((object)folder, name) != null)
                        throw new IOException(AppLang.T(72,"로그인 작업 해제 확인 실패"));
                }
                return;
            }
            if (prior != null && (bool)prior.Enabled && Matches((string)prior.Xml, sid, installed)) return;
            dynamic task = scheduler.NewTask(0);
            task.RegistrationInfo.Description = AppLang.T(73,"OXP3 CPU Boost · 사용자 로그인 시 백그라운드 감시 시작");
            task.Principal.UserId = sid;
            task.Principal.LogonType = Interactive;
            task.Principal.RunLevel = 1;
            task.Settings.Enabled = true;
            task.Settings.ExecutionTimeLimit = "PT0S";
            task.Settings.DisallowStartIfOnBatteries = false;
            task.Settings.StopIfGoingOnBatteries = false;
            task.Settings.RunOnlyIfIdle = false;
            task.Settings.RunOnlyIfNetworkAvailable = false;
            task.Settings.MultipleInstances = 2; // IgnoreNew
            dynamic trigger = task.Triggers.Create(AtLogon);
            trigger.UserId = sid;
            trigger.Enabled = true;
            dynamic action = task.Actions.Create(Execute);
            action.Path = installed;
            action.Arguments = Argument;
            action.WorkingDirectory = Path.GetDirectoryName(installed);
            folder.RegisterTaskDefinition(name, task, CreateOrUpdate, sid, null, Interactive);
            dynamic registered = Lookup((object)folder, name);
            if (registered == null || !(bool)registered.Enabled || !Matches((string)registered.Xml, sid, installed))
                throw new IOException(AppLang.T(74,"로그인 예약을 저장한 뒤 실행 경로와 계정을 확인할 수 없습니다."));
        }

        private static bool SameUser(string id, string sid)
        {
            if (String.Equals(id, sid, StringComparison.OrdinalIgnoreCase)) return true;
            if (String.IsNullOrEmpty(id) || id.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase)) return false;
            try { return new NTAccount(id).Translate(typeof(SecurityIdentifier)).Value == sid; }
            catch (IdentityNotMappedException) { return false; }
        }

        internal static bool Matches(string xml, string sid, string installed)
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.LoadXml(xml);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("t", "http://schemas.microsoft.com/windows/2004/02/mit/task");
            Func<string,string> read = path => {
                var n = doc.SelectSingleNode("/t:Task/" + path, ns);
                return n == null ? "" : n.InnerText;
            };
            return doc.SelectNodes("/t:Task/t:Triggers/*",ns).Count == 1 &&
                doc.SelectNodes("/t:Task/t:Actions/*",ns).Count == 1 &&
                SameUser(read("t:Triggers/t:LogonTrigger/t:UserId"),sid) &&
                read("t:Triggers/t:LogonTrigger/t:Enabled") != "false" &&
                SameUser(read("t:Principals/t:Principal/t:UserId"),sid) &&
                read("t:Principals/t:Principal/t:LogonType") == "InteractiveToken" &&
                read("t:Principals/t:Principal/t:RunLevel") == "HighestAvailable" &&
                read("t:Settings/t:DisallowStartIfOnBatteries") == "false" &&
                read("t:Settings/t:StopIfGoingOnBatteries") == "false" &&
                read("t:Settings/t:ExecutionTimeLimit") == "PT0S" &&
                String.Equals(read("t:Actions/t:Exec/t:Command"),installed,StringComparison.OrdinalIgnoreCase) &&
                String.Equals(read("t:Actions/t:Exec/t:WorkingDirectory"),Path.GetDirectoryName(installed),StringComparison.OrdinalIgnoreCase) &&
                read("t:Actions/t:Exec/t:Arguments") == Argument;
        }
    }
}
