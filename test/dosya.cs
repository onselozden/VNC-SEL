using System;using System.Collections.Generic;using System.IO;using System.Threading;using VncSel;
class D{static void Main(string[] a){int port=int.Parse(a[0]);var c=new Istemci();var ha=new ManualResetEvent(false);c.DosyaHazir=()=>ha.Set();var bit=new AutoResetEvent(false);c.Dosya.BittiGeldi=(i,o,s)=>{Console.WriteLine("BITTI "+o+" "+s);bit.Set();};
 Teklif gelen=null;var tg=new AutoResetEvent(false);c.Dosya.TeklifGeldi=t=>{gelen=t;tg.Set();};
 c.Baglan("127.0.0.1",port,"1");new Thread(()=>{try{c.Calis();}catch(Exception e){Console.WriteLine("SON "+e.Message);}}){IsBackground=true}.Start();Console.WriteLine("dosya "+ha.WaitOne(5000));
 var y=new[]{"/tmp/kay/klasör","/tmp/kay/buyuk.bin","/tmp/kay/boş.txt"};var l=Aktarim.Listele(y,()=>false);var sw=System.Diagnostics.Stopwatch.StartNew();c.Dosya.TeklifEt(l,0);bit.WaitOne(120000);Console.WriteLine("pano "+Aktarim.Topla(l)/1048576.0/sw.Elapsed.TotalSeconds+" MB/s");
 for(int i=0;i<2;i++){c.Dosya.TeklifEt(Aktarim.Listele(new[]{"/tmp/kay/klasör","/tmp/kay/boş.txt"},()=>false),1);bit.WaitOne(60000);}
 l=Aktarim.Listele(new[]{"/tmp/kay/silinen.txt","/tmp/kay/boş.txt"},()=>false);File.Delete("/tmp/kay/silinen.txt");c.Dosya.TeklifEt(l,1);bit.WaitOne(60000);
 l=Aktarim.Listele(new[]{"/tmp/kay/buyuk.bin"},()=>false);var id=c.Dosya.TeklifEt(l,1);Thread.Sleep(400);c.Dosya.IptalEt(id);bit.WaitOne(60000);
 l=new List<DosyaKaydi>{new DosyaKaydi{Ad="..\\..\\kotu.txt",Yol="/tmp/kay/boş.txt"}};c.Dosya.TeklifEt(l,1);bit.WaitOne(60000);
 File.WriteAllText("/tmp/ds/kopyala","/tmp/kay/klasör\n/tmp/kay/buyuk.bin\n");tg.WaitOne(10000);Directory.CreateDirectory("/tmp/inen");List<string> u;int at;sw.Restart();c.Dosya.Indir(gelen,"/tmp/inen",()=>null,n=>{},()=>false,out u,out at);Console.WriteLine("indi "+string.Join(";",u)+" atlanan "+at+" "+gelen.Toplam/1048576.0/sw.Elapsed.TotalSeconds+" MB/s");}}
