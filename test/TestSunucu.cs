using System;using System.Drawing;using System.Drawing.Imaging;using System.Runtime.InteropServices;using System.Threading;using System.IO;
namespace VncSel{
unsafe class TestEkran:EkranKaynak{IntPtr m;Bitmap b;int n;static int sayac;bool ilk=true;
 public TestEkran(){W=1280;H=720;m=Marshal.AllocHGlobal(W*H*4);Bits=(uint*)m;b=new Bitmap(W,H,W*4,PixelFormat.Format32bppRgb,m);}
 public override bool Yakala(){using(var g=Graphics.FromImage(b)){if(n==0){using(var f=new Bitmap("/tmp/masa.png"))g.DrawImage(f,0,0,W,H);}
  n++;}return true;}
 public override bool ImlecDegisti(out Imlec i){i=new Imlec{W=8,H=8,X=0,Y=0,Bgra=new byte[256],Maske=new byte[8]};for(int k=0;k<8;k++)i.Maske[k]=(byte)(255<<(7-k));bool r=ilk;ilk=false;return r;}
 public override void Dispose(){b.Dispose();Marshal.FreeHGlobal(m);}
 public class G:IGirdi{public void Fare(int x,int y,int d,int w,int h){if(d!=0){Interlocked.Increment(ref sayac);Console.WriteLine("fare "+x+","+y+" "+d);}}
  public void Tus(uint k,int c,bool b){Interlocked.Increment(ref sayac);Console.WriteLine("tus "+k.ToString("x")+" "+c.ToString("x")+" "+b);}public void Birak(){}}}
class M{static void Main(string[] a){string p=a[0];var tuz=Kripto.Rastgele(16);var an=Kripto.ParolaAnahtari(p,tuz,Kripto.Tur);
 SunucuAyar.Oku=()=>new SunucuAyar{Tuz=tuz,Anahtar=an};EkranKaynak.Olustur=()=>new TestEkran();Sunucu.Gunluk=s=>Console.WriteLine("LOG "+s);
 var s0=new Sunucu{GirdiYap=()=>new TestEkran.G(),PanoYaz=t=>Console.WriteLine("PANO "+t),Kullanici=()=>"onsel",Kimligi=()=>"ABCDEF|AABBCCDDEEFF"};s0.Degisti=()=>Console.WriteLine("BAGLI "+string.Join(",",s0.Bagli()));string kk="/tmp/ds/";System.IO.Directory.CreateDirectory(kk+"masa");s0.Masaustu=()=>kk+"masa";s0.AlimKlasoru=()=>{var y=kk+Guid.NewGuid().ToString("N");System.IO.Directory.CreateDirectory(y);return y;};s0.PanoDosya=(l,k)=>Console.WriteLine("PANODOSYA "+string.Join(";",l));
 new Thread(()=>{for(;;){Thread.Sleep(300);if(System.IO.File.Exists("/tmp/ds/kopyala")){var y=System.IO.File.ReadAllLines("/tmp/ds/kopyala");System.IO.File.Delete("/tmp/ds/kopyala");s0.DosyaBildir(y);}}}){IsBackground=true}.Start();s0.Baslat(5900,5909);Console.WriteLine("kapi "+s0.Kapi);
 Thread.Sleep(8000);s0.PanoGonder("şğüİ pano");Thread.Sleep(-1);}}}
