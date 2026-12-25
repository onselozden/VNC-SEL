import subprocess as sp,time,re,os,shutil
O='/tmp/cikti/';g=open(O+'gunluk.txt','w',buffering=1)
def sh(c,t=60):
    try:r=sp.run(c,shell=True,capture_output=True,timeout=t);return (r.stdout+r.stderr).decode('utf8','replace')
    except Exception as e:return str(e)
def say(*a):print(*a,file=g);print(*a)
n=[0]
def foto(ad):n[0]+=1;sh(f'adb exec-out screencap -p > {O}{n[0]:02d}-{ad}.png')
def bul(s):
    for _ in range(4):
        sh('adb shell uiautomator dump /sdcard/u.xml');x=sh('adb shell cat /sdcard/u.xml')
        for m in re.finditer(r'<node [^>]*?>',x):
            t=m.group(0);a=re.search(r' text="([^"]*)"',t);b=re.search(r'content-desc="([^"]*)"',t);k=re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"',t)
            if (a and s in a.group(1)) or (b and s==b.group(1)):v=list(map(int,k.groups()));return (v[0]+v[2])//2,(v[1]+v[3])//2
        time.sleep(1)
    say('BULUNAMADI',s)
def bas(s,b=1.5,uzun=False):
    k=bul(s)
    if k:sh(f'adb shell input {"swipe %d %d %d %d 800"%(k+k) if uzun else "tap %d %d"%k}');time.sleep(b)
shutil.copy('android/deneme/masa.png','/tmp/masa.png');log=open(O+'sunucu.txt','w');os.environ['LANG']='C.UTF-8'
p=sp.Popen(['mono','android/deneme/ts26.exe','kisadenemekey123'],stdout=log,stderr=log);time.sleep(4)
say(sh('adb install -r '+O+'VNC-SEL-Viewer.apk',180));sh('adb logcat -c');sh('adb shell settings put secure immersive_mode_confirmations confirmed');sh('adb shell settings put secure show_ime_with_hard_keyboard 1')
def isaret(s):log.write('--- '+s+'\n');log.flush()
sh('adb shell settings put global hide_error_dialogs 1');time.sleep(75);sh('adb shell am start -n com.onsel.vncsel/.AnaActivity');time.sleep(9);foto('key-sor');sh('adb shell input text kisa');sh('adb shell input keyevent 66');time.sleep(2);foto('key-kisa');sh('adb shell input text denemekey123');foto('key-yazildi');sh('adb shell input keyevent 66');time.sleep(2);foto('key-kaydedildi');bas('Kapat');time.sleep(3);foto('liste')
bas('Menü');foto('menu');bas('Hakkında');foto('hakkinda');bas('Kapat')
bas('onsel',uzun=True);foto('pcmenu');bas('Favorilere ekle');foto('favori')
foto('liste-30sn');isaret('baglan');bas('IP ile');sh('adb shell input text 10.0.2.2');sh('adb shell input keyevent 66');time.sleep(7);foto('dikey')
sh('adb shell settings put system accelerometer_rotation 0; adb shell settings put system user_rotation 1');time.sleep(3);foto('yatay')
s=re.findall(r'(\d+)x(\d+)',sh('adb shell wm size'))[-1];H,W=sorted(map(int,s))[0],sorted(map(int,s))[1]
isaret('fare kaydir+tikla');sh(f'adb shell input swipe {W//3} {H//2} {W//3+300} {H//2+100} 300');sh(f'adb shell input tap {W//3} {H//2}');time.sleep(1)
isaret('uzun = sag tik');sh(f'adb shell input swipe {W//3} {H//2} {W//3} {H//2} 900');time.sleep(1);foto('fare')
isaret('cad');bas('Ctrl+Alt+Del')
bas('Oran');foto('oran');bas('%200');foto('200');bas('Oran');bas('Sığdır')
bas('Kalite');foto('kalite');bas('Kayıpsız',3);foto('kayipsiz')
isaret('klavye');bas('Klavye',3);foto('klavye');sh('adb shell input text "Merhaba1"');isaret('ctrl+c');bas('Ctrl');foto('ctrl');sh('adb shell input text c');bas('Klavye',2);foto('klavye-kapali')
isaret('dokunma');sh('adb shell cmd clipboard set-primary-clip "telefondan pano"');bas('Fare');foto('kontrol');bas('Dokunma: bast');sh(f'adb shell input tap {W//3} {H//2}');time.sleep(1);foto('dokunma')
isaret('kopma');p.kill();time.sleep(3);foto('koptu');p=sp.Popen(['mono','android/deneme/ts26.exe','kisadenemekey123'],stdout=log,stderr=log);time.sleep(14);foto('geri-baglandi')
isaret('arka plan');sh('adb shell input keyevent HOME');time.sleep(3);foto('ana-ekran');sh('adb shell am start -n com.onsel.vncsel/.AnaActivity --activity-reorder-to-front');time.sleep(2);foto('don')
sh('adb shell settings put system user_rotation 0');sh('adb shell am force-stop com.onsel.vncsel');p.kill();time.sleep(1);p=sp.Popen(['mono','android/deneme/ts26.exe','baskabirkey456'],stdout=log,stderr=log);time.sleep(4)
isaret('yanlis key');sh('adb shell cmd uimode night yes');sh('adb shell am start -n com.onsel.vncsel/.AnaActivity');time.sleep(7);foto('koyu-liste');bas('IP ile');sh('adb shell input text 10.0.2.2');sh('adb shell input keyevent 66');time.sleep(9);foto('key-farkli');bas('Vazgeç');bas('Menü');bas('değiştir',2);sh('adb shell input text baskabirkey456');sh('adb shell input keyevent 66');time.sleep(2);bas('Kapat');bas('10.0.2.2',9);foto('yeni-key-baglandi')
k=bul('Ctrl+Alt+Del')
sh('adb shell "input tap 400 900; input tap 400 900"')
isaret('ip');sh('adb shell input keyevent BACK');time.sleep(1);sh('adb shell input keyevent BACK');time.sleep(1);foto('kapatsor');bas('Kapat');foto('liste-son');bas('IP ile');sh('adb shell input text 8.8.8.8');foto('ip');sh('adb shell input keyevent 66');time.sleep(1);foto('ip-dis')
say(sh('adb logcat -d -s AndroidRuntime:E'));say('BITTI');p.kill()
