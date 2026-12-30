import glob,io,struct,os
from PIL import Image,ImageDraw,ImageFont
fp=glob.glob('/usr/share/fonts/**/DejaVuSans-Bold.ttf',recursive=True)[0];S=1024;TR=(255,138,0) # turuncu
def yap(ad,rozet):
    im=Image.new('RGBA',(S,S),(0,0,0,0));m=Image.new('L',(S,S),0);ImageDraw.Draw(m).rounded_rectangle([0,0,S-1,S-1],220,fill=255)
    bg=Image.new('RGBA',(S,S),(20,24,31,255));ImageDraw.Draw(bg).polygon([(S,0),(S,S),(0,S)],fill=(10,92,255,255));im.paste(bg,(0,0),m);d=ImageDraw.Draw(im)
    kucuk=im.copy()
    def y(d,t,cx,cy,b):
        f=ImageFont.truetype(fp,b);k=d.textbbox((0,0),t,font=f);d.text((cx-(k[2]+k[0])/2,cy-(k[3]+k[1])/2),t,font=f,fill='white')
    y(d,'VNC',S//2,320,360);y(d,'SEL',310,650,220)
    def rz(d,c,r):
        d.ellipse([c-r,c-r,c+r,c+r],fill='white');q=r-r*0.13;d.ellipse([c-q,c-q,c+q,c+q],fill=(20,24,31,255));u=r/100
        if rozet=='S':
            d.rounded_rectangle([c-54*u,c-46*u,c+54*u,c+26*u],int(10*u),outline='white',width=int(15*u));d.rectangle([c-8*u,c+24*u,c+8*u,c+46*u],fill='white');d.rounded_rectangle([c-32*u,c+40*u,c+32*u,c+54*u],int(5*u),fill='white')
        else: d.polygon([(c+x*u,c+y*u) for x,y in ((-34,-56),(-34,44),(-10,22),(8,60),(29,50),(11,13),(44,11))],fill=TR)
    rz(d,775,205)
    dk=ImageDraw.Draw(kucuk);y(dk,'V',380,390,740);rz(dk,715,295)
    os.makedirs(ad,exist_ok=True);im.resize((96,96),Image.LANCZOS).save(ad+'/logo96.png');im.resize((512,512),Image.LANCZOS).save(ad+'/logo.png');g=[]
    for n in (16,20,24,32,40,48,64,128,256):
        k=(kucuk if n<=32 else im).resize((n,n),Image.LANCZOS)
        if n==256: o=io.BytesIO();k.save(o,'PNG');v=o.getvalue()
        else:
            v=struct.pack('<IiiHHIIiiII',40,n,n*2,1,32,0,0,0,0,0,0)+k.transpose(Image.FLIP_TOP_BOTTOM).tobytes('raw','BGRA')+bytes(((n+31)//32)*4*n)
        g.append((n,v))
    o=6+16*len(g);h=struct.pack('<HHH',0,1,len(g));t=b''
    for n,v in g: h+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(v),o+len(t));t+=v
    open(ad+'/logo.ico','wb').write(h+t)
yap('assets/Server','S');yap('assets/Viewer','V')
