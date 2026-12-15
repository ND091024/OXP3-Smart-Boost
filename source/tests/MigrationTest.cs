using System;
using System.IO;
namespace OXP3Boost{
class MigrationTest{
 static void Main(){
  string root=Environment.GetEnvironmentVariable("PUBLIC_FIXTURE");
  if(string.IsNullOrEmpty(root)||Path.GetDirectoryName(Paths.DirectoryPath)!=root||Directory.Exists(Paths.DirectoryPath))throw new Exception("fresh fixture required");
  var build=Environment.GetEnvironmentVariable("SOURCE_BUILD");
  string prev=Path.Combine(root,"OXP3Boost-"+build);
  Directory.CreateDirectory(prev);
  string xml=@"<Settings><Games><string>C:\Games\FC27.exe</string><string>D:\Games\sim.exe</string></Games><Adaptive><GamePower><File>C:\Games\FC27.exe</File><SmartW>35</SmartW><Mode>1</Mode><ManualW>40</ManualW></GamePower><GamePower><File>D:\Games\sim.exe</File><Preview>true</Preview></GamePower></Adaptive><FullGames><string>C:\Games\FC27.exe</string></FullGames><Enabled>true</Enabled><BlackTheme>true</BlackTheme><StartAtLogin>true</StartAtLogin></Settings>";
  File.WriteAllText(Path.Combine(prev,"settings.xml"),xml);
  var pending=Path.Combine(prev,"tdp-restore.txt");File.WriteAllText(pending,"test");
  try{Paths.Load();throw new Exception("missing guard");}catch(IOException){}
  File.Delete(pending);
  var v=Paths.Load();
  if(!v.BlackTheme||!v.Enabled||v.StartAtLogin||v.Games.Count!=2||v.FullGames.Count!=0||!GamePower.For(v,v.Games[0]).OwnsCpu||GamePower.For(v,v.Games[1]).OwnsCpu||AppLang.Saved!=1)throw new Exception("migrate");
  if(File.ReadAllText(Paths.ConfigPath).Contains("SmartW")||File.ReadAllText(Path.Combine(prev,"settings.xml"))!=xml)throw new Exception("storage");
  if(Paths.Load().Games.Count!=2)throw new Exception("reload");
  Console.WriteLine("PASS "+build+" migration, theme, language, game list, paused state, pending guard, previous file unchanged");
 }
}}
