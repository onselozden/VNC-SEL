$ErrorActionPreference='Continue'; New-Item -ItemType Directory -Force C:\tmp,C:\ortak | Out-Null; Copy-Item masa.png C:\tmp\; icacls C:\ortak /grant 'Everyone:(OI)(CI)F' | Out-Null; New-Item -ItemType Directory -Force D:\tmp | Out-Null; Copy-Item masa.png D:\tmp\
Copy-Item uzak.exe C:\ortak\
"oturum $env:SESSIONNAME $((Get-Process -Id $PID).SessionId)"
Start-Process .\ts.exe -ArgumentList '"deneme keyi 12345"' -RedirectStandardOutput sunucu.txt -WindowStyle Hidden; Start-Process .\sahte.exe; Start-Sleep 5
$p=Start-Process .\denev.exe -PassThru; if(-not $p.WaitForExit(60000)){$p.Kill();'denev zaman'}
Set-ItemProperty 'HKLM:\System\CurrentControlSet\Control\Terminal Server' fDenyTSConnections 0; Start-Service TermService
$s='Dn'+[guid]::NewGuid().ToString('N').Substring(0,8)+'!9'; net user denek $s /add | Out-Null; net localgroup 'Remote Desktop Users' denek /add | Out-Null; net localgroup Administrators denek /add | Out-Null
New-Item -Force 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services' | Out-Null
foreach($k in 'HKLM:\SOFTWARE\Microsoft\Terminal Server Client','HKCU:\SOFTWARE\Microsoft\Terminal Server Client'){New-Item -Force $k|Out-Null; New-ItemProperty -Force $k AuthenticationLevelOverride -PropertyType DWord -Value 0|Out-Null}
New-Item -Force HKLM:\SOFTWARE\Policies\Microsoft\Windows\OOBE|Out-Null; New-ItemProperty -Force HKLM:\SOFTWARE\Policies\Microsoft\Windows\OOBE DisablePrivacyExperience -PropertyType DWord -Value 1|Out-Null
Get-ScheduledTask -TaskName ServerManager -ErrorAction SilentlyContinue | Disable-ScheduledTask | Out-Null
New-ItemProperty -Force HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run uzak -Value 'C:\ortak\uzak.exe'|Out-Null
$p=Start-Process .\dener.exe -ArgumentList 'denek',$s -PassThru; if(-not $p.WaitForExit(170000)){$p.Kill();'dener zaman'}
foreach($f in 'vnc.txt','sahte.txt','sunucu.txt','rdp.txt','C:\ortak\uzak.txt',"$env:APPDATA\RDP-SEL\hata.txt","$env:APPDATA\VNC-SEL\hata.txt"){"##### $f"; if(Test-Path $f){Get-Content $f -Tail 120}}
