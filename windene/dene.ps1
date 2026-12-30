$ErrorActionPreference='Continue'; New-Item -ItemType Directory -Force C:\tmp,C:\ortak | Out-Null; Copy-Item masa.png C:\tmp\; icacls C:\ortak /grant 'Everyone:(OI)(CI)F' | Out-Null; New-Item -ItemType Directory -Force D:\tmp | Out-Null; Copy-Item masa.png D:\tmp\
Copy-Item uzak.exe C:\ortak\
"oturum $env:SESSIONNAME $((Get-Process -Id $PID).SessionId)"
Start-Process .\ts.exe -ArgumentList '"deneme keyi 12345"' -RedirectStandardOutput sunucu.txt -WindowStyle Hidden; Start-Process .\sahte.exe; Start-Sleep 5
$p=Start-Process .\denev.exe -PassThru; if(-not $p.WaitForExit(60000)){$p.Kill();'denev zaman'}
foreach($f in 'vnc.txt','sahte.txt','sunucu.txt','rdp.txt','C:\ortak\uzak.txt',"$env:APPDATA\RDP-SEL\hata.txt","$env:APPDATA\VNC-SEL\hata.txt"){"##### $f"; if(Test-Path $f){Get-Content $f -Tail 120}}
