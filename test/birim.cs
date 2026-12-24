using System;using System.IO;using VncSel;
unsafe class T{static void Main(){
 var r=new Random(3);var s=new Sikistirici();var a=new Acici();var hep=new MemoryStream();var ham=new MemoryStream();
 for(int t=0;t<60;t++){int n=r.Next(1,200000);var b=new byte[n];int m=r.Next(4);for(int i=0;i<n;i++)b[i]=(byte)(m==0?r.Next(256):m==1?i/50:m==2?r.Next(3):0);
  var y=new Yazici();s.Yaz(b,n,y);hep.Write(y.B,0,y.N);ham.Write(b,0,n);int o,l;var c=a.Coz(y.Al(),y.N,out o,out l);if(l!=n)throw new Exception("boy "+l+" "+n);for(int i=0;i<n;i++)if(c[o+i]!=b[i])throw new Exception("fark");}
 File.WriteAllBytes("/tmp/z.bin",hep.ToArray());File.WriteAllBytes("/tmp/h.bin",ham.ToArray());
 // Python'un sync flush'li akisini coz
 var pz=File.ReadAllBytes("/tmp/py.z");var ph=File.ReadAllBytes("/tmp/py.h");var a2=new Acici();int p=0,q=0;while(p<pz.Length){int l=BitConverter.ToInt32(pz,p);p+=4;var g=new byte[l];Array.Copy(pz,p,g,0,l);p+=l;int o,u;var c=a2.Coz(g,l,out o,out u);for(int i=0;i<u;i++)if(c[o+i]!=ph[q++])throw new Exception("py");}if(q!=ph.Length)throw new Exception("pyboy");
 // karo
 for(int t=0;t<3000;t++){int w=r.Next(1,65),h=r.Next(1,65);var px=new uint[64*64];int rk=new[]{1,2,3,5,16,17,100,127,128,5000}[r.Next(10)];uint v=0;for(int i=0;i<px.Length;i++){if(r.Next(4)<t%5)v=(uint)r.Next(rk)*7919;px[i]=v|0xFF000000;}
  var y=new Yazici();var k=new Karo();var d=new uint[64*64];fixed(uint*pp=px)fixed(uint*dd=d){k.Zrle(pp,64,w,h,new PikselBicimi(),y);int e=Karo.Coz(y.B,0,y.N,dd,64,w,h);if(e!=y.N)throw new Exception("kboy");for(int yy=0;yy<h;yy++)for(int x=0;x<w;x++)if(d[yy*64+x]!=px[yy*64+x])throw new Exception("karo");}}
 Console.WriteLine(BitConverter.ToString(DesEcb.Sifrele(new byte[]{0x13,0x34,0x57,0x79,0x9B,0xBC,0xDF,0xF1},new byte[]{1,0x23,0x45,0x67,0x89,0xAB,0xCD,0xEF}))+" beklenen 85-E8-13-54-0F-0A-B4-05");
 var x1=Kripto.GizliUs();var x2=Kripto.GizliUs();var sw=System.Diagnostics.Stopwatch.StartNew();Console.WriteLine(Kripto.Esit(Kripto.OrtakSir(Kripto.Acik(x1),x2),Kripto.OrtakSir(Kripto.Acik(x2),x1))+" dh "+sw.ElapsedMilliseconds+"ms");
}}
