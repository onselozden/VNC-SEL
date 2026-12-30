set -e; mkdir -p bin
# Keysiz kurulum için gömülü anahtar çifti (depoda durmaz, yoksa üretilir)
[ -f ozel/gizli/ozel.bin ] && [ -f ozel/gizli/acik.bin ] || python3 - <<'PY'
import os,re
os.makedirs('ozel/gizli',exist_ok=True); p=int(re.search(r'Parse\("0(f[0-9a-f]+)"',open('ortak/Kripto.cs',encoding='utf8').read()).group(1),16)
b=bytearray(os.urandom(40)); b[0]&=0xFE; b[39]|=0x80; open('ozel/gizli/ozel.bin','wb').write(b); open('ozel/gizli/acik.bin','wb').write(pow(2,int.from_bytes(b,'little'),p).to_bytes(256,'big'))
PY
REF=${REF:-../reference-assemblies/v4.5}  # gerçek .NET Framework 4.5 (github.com/mono/reference-assemblies)
R=-r:System.Numerics,System.Drawing,System.Windows.Forms,System.ServiceProcess,System.Security,Microsoft.CSharp,System.Core,System.IO.Compression
export LC_ALL=C.UTF-8; derle() { n=$1; ek="$2"; d=$(echo $n|tr A-Z a-z)
cat > /tmp/$n.rc <<X
1 ICON "assets/$n/logo.ico"
1 24 "assets/$n.manifest"
1 VERSIONINFO
FILEVERSION 3,0,0,0
PRODUCTVERSION 3,0,0,0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "041F04E6"
BEGIN
VALUE "CompanyName", "Onsel Ozden"
VALUE "FileDescription", "VNC-SEL $n"
VALUE "FileVersion", "3.0"
VALUE "ProductName", "VNC-SEL"
VALUE "OriginalFilename", "VNC-SEL-$n.exe"
END
END
BLOCK "VarFileInfo"
BEGIN
VALUE "Translation", 0x41F, 1254
END
END
X
x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -O res -i /tmp/$n.rc -o /tmp/$n.res
mcs -unsafe -optimize -nostdlib -noconfig -lib:$REF -r:$REF/mscorlib.dll,$REF/System.dll,$REF/System.Core.dll $R -target:winexe -win32res:/tmp/$n.res -resource:assets/$n/logo96.png,logo96.png -resource:assets/$n/logo.ico,logo.ico -out:bin/VNC-SEL-$n.exe $d/*.cs ortak/*.cs ozel/*.cs $ek 2>&1 | grep -v warning || true
}
rm -f bin/*; derle Server "-resource:ozel/gizli/acik.bin,acik.bin"
# Windows 7 Server: .NET 3.5, AnyCPU (32 ve 64 bit aynı exe)
W=${REF7:-$REF/../v2.0}; sed 's/VNC-SEL-Server.exe/VNC-SEL-Server-Win7.exe/' /tmp/Server.rc > /tmp/Server7.rc
x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -O res -i /tmp/Server7.rc -o /tmp/Server7.res
mcs -unsafe -optimize -d:NET35 -nostdlib -noconfig -r:$W/mscorlib.dll,$W/System.dll,$W/System.Core.dll,$W/System.Drawing.dll,$W/System.Windows.Forms.dll,$W/System.ServiceProcess.dll,$W/System.Security.dll -target:winexe -win32res:/tmp/Server7.res -resource:assets/Server/logo96.png,logo96.png -resource:assets/Server/logo.ico,logo.ico -resource:ozel/gizli/acik.bin,acik.bin -out:bin/VNC-SEL-Server-Win7.exe server/*.cs ortak/*.cs ozel/*.cs w7/*.cs 2>&1 | grep -v warning || true
derle Viewer "ozel/viewer/*.cs -resource:ozel/gizli/ozel.bin,ozel.bin"
ls -l bin/VNC-SEL-*
