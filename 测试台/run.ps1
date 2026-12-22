# 在沙盒里跑测试台。用法：.\run.ps1 -Name act1 -Json '{"Acts":["..."],"ActIndexes":[0]}'
param([string]$Name, [string]$Json, [string]$Box = "sandbox", [string]$Lang = "zhs")
# 同时最多两个游戏，多了整台电脑都会卡死。
$running = @(Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue).Count
if ($running -ge 2) { throw "已经有 $running 个游戏在跑，等它们结束再开。" }
$root = "$env:LOCALAPPDATA\Temp\cs_audit"
$sb = "$root\$Box"
$out = "$root\bench_$Name"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null
$data = "$sb\appdata_$Name"
if (Test-Path $data) { Remove-Item $data -Recurse -Force }
New-Item -ItemType Directory -Force "$data\SlayTheSpire2\default\1" | Out-Null
(Get-Content "$sb\settings_template.save" -Raw).Replace('"language": "zhs"', "`"language`": `"$Lang`"") | Set-Content "$data\SlayTheSpire2\default\1\settings.save" -Encoding utf8NoBOM -NoNewline
$config = $Json | ConvertFrom-Json
$config | Add-Member Out $out.Replace('\', '/') -Force
[IO.File]::WriteAllText("$out\config.json", ($config | ConvertTo-Json -Depth 5))
$old = $env:APPDATA
$env:APPDATA = $data
$game = Start-Process -PassThru "$sb\SlayTheSpire2.exe" -ArgumentList '--force-steam=off', "--bench=$out\config.json" -WorkingDirectory $sb
$game.PriorityClass = "BelowNormal"
$env:APPDATA = $old
