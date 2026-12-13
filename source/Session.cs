using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;

namespace OXP3Boost
{
    internal static class SettingsLaunch
    {
        // An on-demand task starts the monitor outside Steam's application process tree.
        // The installer and shortcut remain ordinary EXEs running as the current user.
        private static void StartWorker(string installed)
        {
            string sid = WindowsIdentity.GetCurrent().User.Value;
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            scheduler.Connect();
            dynamic folder = scheduler.GetFolder(@"\");
            dynamic task = scheduler.NewTask(0);
            task.RegistrationInfo.Description = AppLang.T(175,"OXP3 CPU 부스트 게임 감시 (설정 창에서 시작)");
            task.Principal.UserId = sid;
            task.Principal.LogonType = 3; // TASK_LOGON_INTERACTIVE_TOKEN
            task.Principal.RunLevel = 0;
            task.Settings.ExecutionTimeLimit = "PT0S";
            task.Settings.DisallowStartIfOnBatteries = false;
            task.Settings.StopIfGoingOnBatteries = false;
            task.Settings.AllowDemandStart = true;
            task.Settings.MultipleInstances = 2; // IgnoreNew
            dynamic action = task.Actions.Create(0);
            action.Path = installed;
            action.Arguments = "--resident";
            int session = Process.GetCurrentProcess().SessionId;
            // IgnoreNew should only suppress duplicate starts of this release during an upgrade.
            string name = "OXP3Boost-Settings-" + Instance.Version + "-" + sid + "-" + session;
            dynamic registered = folder.RegisterTaskDefinition(name, task, 6, sid, null, 3);
            registered.RunEx(null, 4, session, null);
        }

        internal static int Open(string installed)
        {
            if (Instance.SignalExisting(false, installed)) return 0;
            StartWorker(installed);
            // Upgrades may be waiting for a prior version to finish its pending operation.
            for (int i=0; i<180; i++) {
                if (Instance.SignalExisting(false, installed)) return 0;
                Thread.Sleep(200);
            }
            throw new IOException(AppLang.T(176,"설정 창 시작 대기 시간이 지났습니다. 이전 버전의 업데이트 알림이 있으면 확인한 뒤 다시 실행하세요."));
        }
    }
}
