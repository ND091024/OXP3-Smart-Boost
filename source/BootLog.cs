using System;
using System.IO;
using System.Text;
using System.Globalization;

namespace OXP3Boost
{
    internal sealed class ScanFault
    {
        internal readonly bool Access;
        internal readonly string Detail;
        internal ScanFault(string kind,string file,uint pid,int code){
            Access=kind=="IMAGE" && code==5;
            Detail=kind+" "+file+" PID "+pid+" Win32 "+code;
        }
    }
    internal sealed class ScanNotice
    {
        internal string Previous="";
        internal bool Transition;
        DateTime since;
        string pending="";
        internal bool Observe(bool unknown,string detail,DateTime now){
            string next=unknown?detail:"";
            Transition=next!=pending;
            if(Transition){Previous=pending;pending=next;since=now;}
            return unknown && (now-since).TotalSeconds>=5;
        }
    }

    internal static class BootLog
    {
        static readonly object Gate=new object();
        static string Clean(string s){
            string v=(s??"").Replace(',','_').Replace('"','_').Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
            if(v.IndexOfAny(new[]{'\\','/'})>=0)return "REDACTED";
            if(v.Length>200)v=v.Substring(0,200);
            return v.Length>0 && "=+-@".IndexOf(v[0])>=0?"_"+v:v;
        }
        internal static void Add(string action,uint pid,string game,string detail){
            lock(Gate)try{
                var file=Path.Combine(Paths.DirectoryPath,"boost.csv");
                if(File.Exists(file) && new FileInfo(file).Length>350000){
                    if(File.Exists(file+".old"))File.Delete(file+".old");
                    File.Move(file,file+".old");
                }
                string head=File.Exists(file)?"":"Version,Run,LocalTime,PID,GameExe,Event,Detail\r\n";
                string line="0.7.0,"+UsageLog.Run+","+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture)+","+
                    pid+","+Clean(Path.GetFileName(game??""))+","+Clean(action)+","+Clean(detail);
                File.AppendAllText(file,head+line+"\r\n",Encoding.UTF8);
            }catch{}
        }
    }
}
