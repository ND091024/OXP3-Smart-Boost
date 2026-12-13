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

        internal static void Configure(string installed, bool enabled)
        {
            string sid = WindowsIdentity.GetCurrent().User.Value;
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            scheduler.Connect();
            Apply((object)scheduler, sid, installed, enabled);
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
            string name = "OXP3Boost-Logon-" + sid;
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
            task.Principal.RunLevel = 0;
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
                read("t:Principals/t:Principal/t:RunLevel") != "HighestAvailable" &&
                read("t:Settings/t:DisallowStartIfOnBatteries") == "false" &&
                read("t:Settings/t:StopIfGoingOnBatteries") == "false" &&
                read("t:Settings/t:ExecutionTimeLimit") == "PT0S" &&
                String.Equals(read("t:Actions/t:Exec/t:Command"),installed,StringComparison.OrdinalIgnoreCase) &&
                read("t:Actions/t:Exec/t:Arguments") == Argument;
        }
    }
}
