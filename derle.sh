set -e; mkdir -p bin
REF=${REF:-../reference-assemblies/v4.5}  # git clone https://github.com/mono/reference-assemblies
R=-r:System.Numerics,System.Drawing,System.Windows.Forms,System.ServiceProcess,System.Security,Microsoft.CSharp,System.Core
for n in Server Viewer; do d=$(echo $n|tr A-Z a-z)
cat > /tmp/$n.rc <<X
1 ICON "assets/$n/logo.ico"
1 24 "assets/$n.manifest"
1 VERSIONINFO
FILEVERSION 1,9,0,0
PRODUCTVERSION 1,9,0,0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "041F04E6"
BEGIN
VALUE "CompanyName", "Onsel Ozden"
VALUE "FileDescription", "VNC-SEL $n"
VALUE "FileVersion", "1.9"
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
mcs -unsafe -optimize -nostdlib -noconfig -lib:$REF -r:$REF/mscorlib.dll,$REF/System.dll,$REF/System.Core.dll $R -target:winexe -win32res:/tmp/$n.res -resource:assets/$n/logo96.png,logo96.png -resource:assets/$n/logo.ico,logo.ico -out:bin/VNC-SEL-$n.exe $d/*.cs ortak/*.cs 2>&1 | grep -v warning || true
done; ls -l bin/VNC-SEL-*
