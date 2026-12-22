# 停掉沙盒进程，编译并打包 mod。跑测试前先执行一次。
param([switch]$NoPack)
Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Where-Object Path -like '*cs_audit\sandbox*' | Stop-Process -Force
Start-Sleep 1
Push-Location "$PSScriptRoot\..\工程"
$build = dotnet build -c Release 2>&1
$build | Select-String ' error |个错误' | Select-Object -Unique
if (($build | Select-String '0 个错误') -and -not $NoPack) {
    python tools\repack_pck.py ..\..\_backup\游戏内旧版_2026-12-26\CrimsonSolitaire.pck ..\mod\CrimsonSolitaire.pck | Select-Object -Last 1
}
Pop-Location
