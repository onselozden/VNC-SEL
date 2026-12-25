import subprocess as sp,time,re,os,shutil
O='/tmp/cikti/'
def sh(c,t=90):
    try:r=sp.run(c,shell=True,capture_output=True,timeout=t);return (r.stdout+r.stderr).decode('utf8','replace')
    except Exception as e:return str(e)
g=open(O+'gunluk.txt','w',buffering=1);n=[0]
def say(*a):print(*a,file=g);print(*a)
def foto(ad):n[0]+=1;sh(f'adb exec-out screencap -p > {O}{n[0]:02d}-{ad}.png')
def bul(s):
    for _ in range(4):
        sh('adb shell uiautomator dump /sdcard/u.xml');x=sh('adb shell cat /sdcard/u.xml')
        for m in re.finditer(r'<node [^>]*?>',x):
            t=m.group(0);a=re.search(r' text="([^"]*)"',t);b=re.search(r'content-desc="([^"]*)"',t);k=re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',t)
            if (a and s in a.group(1)) or (b and s==b.group(1)):v=list(map(int,k.groups()));return (v[0]+v[2])//2,(v[1]+v[3])//2
        time.sleep(1)
    say('BULUNAMADI',s)
def bas(s,b=1.5):
    k=bul(s)
    if k:sh('adb shell input tap %d %d'%k);time.sleep(b)
shutil.copy('android/deneme/masa.png','/tmp/masa.png');log=open(O+'sunucu.txt','w');os.environ['LANG']='C.UTF-8'
def isaret(s):log.write('--- '+s+'\n');log.flush()
K='kisadenemekey123';p=sp.Popen(['mono','android/deneme/ts26.exe',K],stdout=log,stderr=log);time.sleep(4)
say(sh('adb install -r '+O+'VNC-SEL-Viewer.apk',180));sh('adb logcat -c');sh('adb shell settings put secure immersive_mode_confirmations confirmed');sh('adb shell settings put global hide_error_dialogs 1')
time.sleep(60);sh('adb shell am start -n com.onsel.vncsel/.AnaActivity');time.sleep(8);sh('adb shell input text '+K);sh('adb shell input keyevent 66');time.sleep(2);foto('key');bas('Kapat')
bas('IP ile');sh('adb shell input text 10.0.2.2');sh('adb shell input keyevent 66');time.sleep(8)
sh('adb shell settings put system accelerometer_rotation 0; adb shell settings put system user_rotation 1');time.sleep(3);foto('ekran')
s=re.findall(r'(\d+)x(\d+)',sh('adb shell wm size'))[-1];H,W=sorted(map(int,s));X,Y=W//3,H//3
def olay(ad,ls):
    isaret(ad);t=['type= raw events','count= 1','speed= 1.0','start data >>'];
    for l in ls:
        if l[0]=='w':t.append('UserWait(%d)'%l[1])
        else:t.append('DispatchPointer(0,0,%d,%d,%d,1.0,1.0,0,1.0,1.0,0,0)'%({'d':0,'u':1,'m':2}[l[0]],l[1],l[2]))
    open('/tmp/m.txt','w').write('\n'.join(t)+'\n');sh('adb push /tmp/m.txt /data/local/tmp/m.txt');r=sh('adb shell monkey -p com.onsel.vncsel -f /data/local/tmp/m.txt 1');say(ad,r[-300:]);time.sleep(1.5)
tik=[('d',X,Y),('w',50),('u',X,Y)]
kay=lambda n,ms:sum([[('m',X+30*i,Y+15*i),('w',ms)] for i in range(1,n+1)],[])
for mod in ('fare','dokunma'):
    if mod=='dokunma':bas('Fare');bas('Dokunma: bast')
    olay(mod+' tek tik',tik)
    olay(mod+' cift tik',tik+[('w',110)]+tik)
    olay(mod+' cift+surukle',tik+[('w',110),('d',X,Y),('w',60)]+kay(15,40)+[('u',X+450,Y+225)])
    foto(mod+'-surukle')
    olay(mod+' hizli cift+surukle',tik+[('w',90),('d',X,Y),('w',20)]+kay(5,15)+[('u',X+150,Y+75)])
    olay(mod+' cift+basili tut',tik+[('w',110),('d',X,Y),('w',1200),('u',X,Y)])
    olay(mod+' duz kaydir',[('d',X,Y),('w',20)]+kay(6,20)+[('u',X+180,Y+90)])
say(sh('adb logcat -d -s AndroidRuntime:E'));say('BITTI');p.kill()
