using System;using System.Collections.Generic;using System.Text;using VncSel;
class K{static int hata;static void T(string ad,bool ok){Console.WriteLine((ok?"ok   ":"HATA ")+ad);if(!ok)hata++;}
static void Sifir(){Liste.L.Clear();}static Kayitli E(string ad,string takma,string ip,string id,string mac,bool aktif){var k=new Kayitli{PcAd=ad,Takma=takma,Ip=ip,Kimlik=id,Mac=mac,Kayit=true,Son=DateTime.UtcNow,Goruldu=aktif?DateTime.UtcNow:DateTime.MinValue};Liste.L.Add(k);return k;}
static void Main(){
 Sifir();E("ESKI","Ayse","10.0.0.5","AAA","M1",false);Liste.Goruldu("10.0.0.9","DESKTOP-YENI","u",5900,"AAA","M1");T("format: ad+ip degisti, anakart ayni",Liste.L.Count==1&&Liste.L[0].Takma=="Ayse"&&Liste.L[0].PcAd=="DESKTOP-YENI"&&Liste.L[0].Ip=="10.0.0.9");
 Sifir();E("PC","Ali","10.0.0.5","AAA","M1",false);Liste.Goruldu("10.0.0.5","PC","u",5900,"BBB","M2");T("ayni ad+ip, farkli anakart -> ayri",Liste.L.Count==2&&Liste.L[1].Takma=="");
 Sifir();E("PC1","Ali","10.0.0.5","AAA","USB",false);Liste.Goruldu("10.0.0.6","PC2","u",5900,"BBB","USB");T("ayni usb ag karti, farkli anakart -> ayri",Liste.L.Count==2);
 Sifir();E("PC1","Ali","10.0.0.5","","M1,M2",false);Liste.Goruldu("10.0.0.6","PC2","u",5900,"","M2");T("anakart yok, mac ayni",Liste.L.Count==1&&Liste.L[0].Takma=="Ali");
 Sifir();E("PC","Ali","10.0.0.5","","M1",false);Liste.Goruldu("10.0.0.6","PC","u",5900,"","M9");T("anakart yok, ad ayni mac farkli -> ayri",Liste.L.Count==2);
 Sifir();E("PC","Ali","10.0.0.5","","",false);Liste.Goruldu("10.0.0.6","PC","u",5900,"AAA","M1");T("eski kayit adla eslesir, kimlik ogrenilir",Liste.L.Count==1&&Liste.L[0].Kimlik=="AAA");
 Sifir();E("PC","Ali","10.0.0.5","","",false);Liste.Goruldu("10.0.0.6","PC","u",5900,"","");T("eski server adla eslesir",Liste.L.Count==1);
 Sifir();E("PC","Ali","10.0.0.5","AAA","M1,M2",true);Liste.Goruldu("10.0.0.6","PC","u",5900,"AAA","M1,M2");T("ikinci ag karti eklenmez",Liste.L.Count==1&&Liste.L[0].Ip=="10.0.0.5");
 Sifir();E("PC1","Ali","10.0.0.5","AAA","M1",true);Liste.Goruldu("10.0.0.6","PC2","u",5900,"AAA","M2");T("ayni kimlikli iki canli PC -> ayri",Liste.L.Count==2);
 Sifir();E("PC","Ali","10.0.0.5","AAA","M1",true);Liste.Goruldu("10.0.0.6","PC","u",5900,"BBB","M2");T("ayni ad+kullanici, iki canli farkli PC",Liste.L.Count==2);
 Sifir();E("","Switch","10.0.0.7","","",false);Liste.Goruldu("10.0.0.7","PCX","u",5900,"CCC","M3");T("elle yazilan ip eslesir",Liste.L.Count==1&&Liste.L[0].PcAd=="PCX");
 Sifir();E("PC","Ali","10.0.0.5","AAA","M1",false);E("","","10.0.0.6","","",false);Liste.Goruldu("10.0.0.6","PC","u",5900,"AAA","M1");T("ayni ip ikinci satir kalmaz",Liste.L.Count==1);
 T("smbios uuid",PcKimlik.Ozet(Tablo(new byte[]{0x11,0x22,0x33,0x44,0x55,0x66,0x77,0x88,0x99,0xAA,0xBB,0xCC,0xDD,0xEE,0xF1,0x02},"SN12345XYZ")).Length==24);
 var bos=new byte[16];T("bos uuid -> seri",PcKimlik.Ozet(Tablo(bos,"SN98X45XYZ")).Length==24);T("bos uuid, doldurulmamis seri -> yok",PcKimlik.Ozet(Tablo(bos,"To be filled by O.E.M."))=="");
 var g=new byte[]{0,2,0,3,0,4,0,5,0,6,0,7,0,8,0,9};T("ortak uuid gecersiz",PcKimlik.Ozet(Tablo(g,"Default string"))=="");T("farkli seri farkli ozet",PcKimlik.Ozet(Tablo(bos,"SN98X45XYZ"))!=PcKimlik.Ozet(Tablo(bos,"SN98X45XYA")));
 Console.WriteLine("hata="+hata);}
static byte[] Tablo(byte[] u,string seri){var b=new List<byte>(new byte[8]);b.AddRange(new byte[]{0,24,0,0});b.AddRange(new byte[20]);b.AddRange(Encoding.ASCII.GetBytes("BIOS\0\0"));b.AddRange(new byte[]{1,27,1,0,1,2,0,0});b.AddRange(u);b.AddRange(new byte[]{6,0,0});b.AddRange(Encoding.ASCII.GetBytes("Marka\0Model\0\0"));b.AddRange(new byte[]{2,15,2,0,1,2,0,3,0,0,0,0,0,10,0});b.AddRange(Encoding.ASCII.GetBytes("ASUS\0B550\0"+seri+"\0\0"));b.AddRange(new byte[]{127,4,3,0,0,0});return b.ToArray();}}
