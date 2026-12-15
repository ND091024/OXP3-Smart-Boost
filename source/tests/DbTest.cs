using System;
using OXP3Boost;
class AppLang{public static string T(int i,string s){return s;}}
class DbTest{static void Main(){
 string p=ConsoleBoostStore.DefaultPath;
 if(p!="tmp/db/fixture.db")throw new Exception("Isolated test fixture required");
 ConsoleBoostStore.Sync(p,false,delegate{},()=>true);
 if(ConsoleBoostStore.Read(p))throw new Exception();
 try{ConsoleBoostStore.Sync(p,true,delegate{throw new System.IO.IOException();},()=>true);}catch(System.IO.IOException){}
 if(ConsoleBoostStore.Read(p))throw new Exception();
 int calls=0;
 try{ConsoleBoostStore.Sync(p,true,delegate{},()=>++calls==1);}catch(System.IO.IOException){}
 if(ConsoleBoostStore.Read(p)||calls!=2)throw new Exception();
 ConsoleBoostStore.Sync(p,true,delegate{},()=>true);
 if(!ConsoleBoostStore.Read(p))throw new Exception();
 Console.WriteLine("PASS boost toggle, failed apply rollback, cancelled switch rollback");
}}
