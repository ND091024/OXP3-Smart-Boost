using System;
using System.Linq;
using System.Security.Principal;
using Microsoft.Win32;
namespace OXP3Boost {
    // Read only the EXE and simulation flag from earlier profile XML.
    public sealed class GamePower {
        public string File;
        public bool Preview;
        internal bool OwnsCpu {get{return !Preview;}}
        internal static GamePower For(Settings s,string file){
            return s.Adaptive.FirstOrDefault(g=>g!=null && string.Equals(file,g.File,StringComparison.OrdinalIgnoreCase))??new GamePower{File=file};
        }
    }
    internal static class Device {
        internal static bool Admin(){
            using(var id=WindowsIdentity.GetCurrent())return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        internal static bool Model(){
            using(var k=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")){
                return k!=null && new[]{"SystemProductName","BaseBoardProduct"}.Any(n=>String.Equals(Convert.ToString(k.GetValue(n)).Trim(),"ONEXPLAYER 3",StringComparison.OrdinalIgnoreCase));
            }
        }
    }
}
