using System;using System.Drawing;using System.Drawing.Imaging;using System.Threading;using VncSel;
unsafe class I{static void Main(string[] a){string m=a[0];int port=int.Parse(a[1]);
 if(m=="kilit"){for(int i=0;i<10;i++){try{new Istemci().Baglan("127.0.0.1",port,"yanlis");}catch(Exception e){Console.Write(e.GetType().Name+":"+e.Message+" | ");}}Console.WriteLine();return;}
 var c=new Istemci();int n=0;c.Cizildi=r=>Interlocked.Increment(ref n);c.PanoGeldi=s=>Console.WriteLine("pano "+s);c.Baglan("127.0.0.1",port,a[2]);new Thread(()=>{try{c.Calis();}catch(Exception e){Console.WriteLine("BITTI "+e.Message);}}){IsBackground=true}.Start();
 Thread.Sleep(4000);c.Pano("çalışıyor ĞÜŞ");Thread.Sleep(5000);Console.WriteLine(c.Ad+" "+c.W+"x"+c.H+" guvenli="+c.Guvenli+" cizim="+n+" KB="+c.GelenBayt/1024);
 fixed(uint*p=c.Resim)using(var b=new Bitmap(c.W,c.H,c.W*4,PixelFormat.Format32bppRgb,(IntPtr)p))b.Save("/tmp/"+m+".png");}}
