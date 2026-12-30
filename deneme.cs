using System;using System.Net;using System.Reflection;
class D{static void Main(string[] a){
 Console.WriteLine("== "+a[0]+" "+Environment.OSVersion+" varsayilan="+(int)ServicePointManager.SecurityProtocol);
 try{var s=Assembly.LoadFrom(a[0]);var t=s.GetType(a[1]+".Guncelleme");var m=t.GetMethod("Bak",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);Console.WriteLine("Bak -> "+m.Invoke(null,null)+" protokol="+(int)ServicePointManager.SecurityProtocol);}
 catch(Exception e){for(var x=e;x!=null;x=x.InnerException)Console.WriteLine("  HATA "+x.GetType().Name+": "+x.Message);}
 foreach(var p in new[]{3072,3072|12288,48|192|3072}){try{ServicePointManager.SecurityProtocol=(SecurityProtocolType)p;using(var w=new WebClient())Console.WriteLine(p+" -> "+w.DownloadString("https://onselozden.github.io/indir/vnc-sel/surum.txt?p="+p).Split('\n')[0]);}catch(Exception e){for(var x=e;x!=null;x=x.InnerException)Console.WriteLine(p+" HATA "+x.Message);}}
}}
