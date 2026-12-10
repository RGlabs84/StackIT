# server-smoke.ps1 [-Wait SEC] : headless dedicated-server smoke for StackIT on WINDOWS.
# Adapted from AwayFromHome's tools/server-smoke.ps1 (itself DvergrAllies', itself BlightedHeart's).
#
# ALWAYS through the machine's gate:
#   powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 6G stackit-server <this file>
#
# Boots a private copy of the dedicated server (%USERPROFILE%\valheim-testbed\autotest-stackit\server-game) with BepInEx
# 5.4.2360 + StackIT (bin/), a fresh world, waits for it, then EDITS the mod's cfg on disk while the server runs and checks that
# the server read it again (the 0.4.0 cfg watcher). It stops the server (a hidden Windows server cannot be sent Ctrl+C: it is
# killed; the shutdown save is not checked). The registry (HKCU\Software\IronGate) is exported before and put back after.
# What this CANNOT show: that held stacks and weights follow a change (needs a client: the autotest's phases L and K).
# Exit 0 PASS, 1 FAIL, 4 NOT ASSESSED, 2/3 could not run.
param([int]$Wait = 300)
$ErrorActionPreference = 'Stop'
$Mod = (Resolve-Path "$PSScriptRoot\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$Steam = 'C:\Program Files (x86)\Steam\steamapps\common\Valheim dedicated server'
$Base = "$env:USERPROFILE\valheim-testbed\autotest-stackit"
$Game = "$Base\server-game"
$Pack = "$Base\pack\BepInExPack_Valheim"
$Dll = "$Mod\bin\Release\net48\StackIT.dll"
$Out = "$Base\server-" + (Get-Date -Format 'yyyyMMdd-HHmmss')
$Version = (Select-String "$Mod\Plugin.cs" -Pattern 'ModVersion = "([^"]+)"').Matches[0].Groups[1].Value

foreach ($f in @($Dll, "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip", "$Steam\valheim_server.exe")) { if (-not (Test-Path $f)) { Write-Output "smoke: missing $f"; exit 2 } }
$newer = @(Get-ChildItem $Mod -Include *.cs, *.csproj -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj|tools)\\' -and $_.LastWriteTime -gt (Get-Item $Dll).LastWriteTime })
if ($newer.Count) { Write-Output "smoke: $($newer[0].Name) is newer than the DLL - rebuild first"; exit 2 }
if (@(Get-Process valheim_server -ErrorAction SilentlyContinue).Count -gt 0) { Write-Output 'smoke: a valheim_server is already running: not starting'; exit 3 }

New-Item -ItemType Directory -Force $Out, "$Out\saves" | Out-Null
robocopy $Steam $Game /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Output "smoke: copying the server failed (robocopy $LASTEXITCODE)"; exit 2 }
if (-not (Test-Path $Pack)) { Expand-Archive "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip" (Split-Path $Pack) -Force }
Copy-Item "$Pack\winhttp.dll", "$Pack\doorstop_config.ini" $Game -Force

$Prof = "$Out\profile"
foreach ($d in 'BepInEx\plugins\Wubarrk-StackIT', 'BepInEx\patchers', 'BepInEx\config') { New-Item -ItemType Directory -Force "$Prof\$d" | Out-Null }
Copy-Item "$Pack\BepInEx\core" "$Prof\BepInEx\" -Recurse
Copy-Item "$Pack\BepInEx\config\BepInEx.cfg" "$Prof\BepInEx\config\"
Copy-Item $Dll, "$Mod\bin\Release\net48\StackIT.pdb" "$Prof\BepInEx\plugins\Wubarrk-StackIT\"

# Verbose Logging on (the summary line "Applied stack ..." is what shows an apply ran), everything else default.
$Cfg = "$Prof\BepInEx\config\wubarrk.stackit.cfg"
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText($Cfg, "[1 - General]`n`nVerbose Logging = true`n", $utf8)
# 9L: a Swedish override (one real key, one unknown) and a broken French file: the override must load, the broken file only warn
$tr = "$Prof\BepInEx\config\StackIT\Translations"
New-Item -ItemType Directory -Force "$tr\Swedish", "$tr\French" | Out-Null
[IO.File]::WriteAllText("$tr\Swedish\test.json", "{ `"stackit_harvest_all`": `"Skörda allt`", `"stackit_not_a_key`": `"x`" }`n", $utf8)
[IO.File]::WriteAllText("$tr\French\broken.json", "{ `"stackit_harvest_all`": `"oops", $utf8)
# only the English dictionary's own lines ({ "stackit_key", "text" }, one per line)
$Tokens = ([regex]::Matches((Get-Content "$Mod\StackITLocalization.cs" -Raw -Encoding utf8), '(?m)^\s*\{\s*"stackit_\w+",\s*"')).Count

$RegKey = 'HKCU\Software\IronGate'
cmd /c "reg export `"$RegKey`" `"$Out\registry-before.reg`" /y >nul 2>&1"
$used = @(Get-NetUDPEndpoint -ErrorAction SilentlyContinue | ForEach-Object LocalPort)
$Port = @(2574, 2576, 2578, 2580) | Where-Object { $used -notcontains $_ -and $used -notcontains ($_ + 1) } | Select-Object -First 1
if (-not $Port) { Write-Output 'smoke: ports 2574-2581 are all in use'; exit 3 }
"date $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'); StackIT $Version sha256 $((Get-FileHash $Dll).Hash.ToLower()); port $Port" | Tee-Object "$Out\run-info.txt"

$env:SteamAppId = '892970'
$p = Start-Process -FilePath "$Game\valheim_server.exe" -WorkingDirectory $Game -PassThru -WindowStyle Hidden -ArgumentList @(
  '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$Prof\BepInEx\core\BepInEx.Preloader.dll`"",
  '-nographics', '-batchmode', '-name', 'StackITSmoke', '-port', "$Port", '-world', 'StackITDedi', '-password', 'stackit1234',
  '-public', '0', '-savedir', "`"$Out\saves`"", '-logFile', "`"$Out\console.log`"")
Write-Output "smoke: server pid $($p.Id), port $Port, waiting up to ${Wait}s"
$ready = $false; $t0 = Get-Date
while (-not $p.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt $Wait) {
  Start-Sleep -Seconds 5
  if (Select-String -Path "$Out\console.log" -Pattern 'Game server connected|Done generating locations|Opened Steam server' -Quiet -ErrorAction SilentlyContinue) {
    $ready = $true; Write-Output "smoke: server up after ~$([int]((Get-Date) - $t0).TotalSeconds) s; letting zones settle 20 s"; Start-Sleep -Seconds 20; break
  }
}

# The live edit: the server owns the settings, so it must read its cfg again on its own. Two changes in one save.
$edited = $false
if ($ready -and -not $p.HasExited -and (Test-Path $Cfg)) {
  $text = [IO.File]::ReadAllText($Cfg)
  $new = [regex]::Replace($text, '(?m)^Stack Size Overrides = .*$', 'Stack Size Overrides = Resin:1000')
  $new = [regex]::Replace($new, '(?m)^Weight Reduction Bonus \(%\) = .*$', 'Weight Reduction Bonus (%) = 25')
  if ($new -ne $text) { [IO.File]::WriteAllText($Cfg, $new, $utf8); $edited = $true; Write-Output 'smoke: cfg edited on disk (Resin:1000, weight bonus 25); waiting 8 s'; Start-Sleep -Seconds 8 }
}

$exitedEarly = $p.HasExited
if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force; Start-Sleep -Seconds 3 }
Remove-Item Env:\SteamAppId -ErrorAction SilentlyContinue
cmd /c "reg export `"$RegKey`" `"$Out\registry-after.reg`" /y >nul 2>&1"
$regDiff = @(Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-after.reg") | ForEach-Object { $_.InputObject })
$regKeys = @($regDiff | Where-Object { $_ -match '^"' } | ForEach-Object { ($_ -split '=')[0].Trim('"') } | Sort-Object -Unique)
$regForeign = @($regKeys | Where-Object { $_ -notmatch '^(unity\.player_session|unity_connect\.)' })
if ($regDiff.Count -gt 0) { cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"; cmd /c "reg import `"$Out\registry-before.reg`" >nul 2>&1" }
cmd /c "reg export `"$RegKey`" `"$Out\registry-restored.reg`" /y >nul 2>&1"
$regRestored = -not (Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-restored.reg"))

$log = "$Prof\BepInEx\LogOutput.log"
$L = if (Test-Path $log) { Get-Content $log -Encoding utf8 } else { @() }
Write-Output '==== StackIT lines (BepInEx log)'
$L | Where-Object { $_ -match 'StackIT' } | Select-Object -First 30
$allErrs = @($L | Where-Object { $_ -match '\[(Error|Fatal)|Exception|NullReference' })
$errs = @($allErrs | Where-Object { $_ -match 'StackIT' })
Write-Output "==== $($allErrs.Count) error / exception line(s), $($errs.Count) naming StackIT"
$allErrs | Group-Object | ForEach-Object { "  $($_.Count)x $($_.Name)" } | Select-Object -First 30

$nMod = @($L | Where-Object { $_ -match "StackIT v$([regex]::Escape($Version)) loaded successfully" }).Count
$clampWarn = @($L | Where-Object { $_ -match 'Keep-stack-on-load: expected' }).Count
$applied = @($L | Where-Object { $_ -match 'StackIT\] Applied stack' }).Count
$reloaded = @($L | Where-Object { $_ -match 'StackIT\] The cfg file changed on disk and was read again' }).Count
$cfgNow = if (Test-Path $Cfg) { [IO.File]::ReadAllText($Cfg) } else { '' }
$locLine = @($L | Where-Object { $_ -match 'StackIT\] Localization: ' }) | Select-Object -First 1
$locOk = $locLine -match 'Localization: 11 languages' -and $locLine -match 'Swedish 1' -and $locLine -match "of $Tokens tokens"
$svOk = @($L | Where-Object { $_ -match 'translation override loaded: Swedish/test\.json' }).Count -eq 1
$unkOk = @($L | Where-Object { $_ -match 'Swedish/test\.json: 1 unknown key\(s\) ignored' -and $_ -match '\[Warning' }).Count -eq 1
$brokenWarn = @($L | Where-Object { $_ -match 'French/broken\.json skipped' -and $_ -match '\[Warning' }).Count -eq 1
$tmpl = Test-Path "$Prof\BepInEx\config\StackIT\Translations\TEMPLATE-English.json"

$why = ''
if (-not (Test-Path $log)) { $why = 'no BepInEx log: BepInEx never started' }
elseif ($exitedEarly) { $why = 'the server exited by itself before it was stopped' }
elseif (-not $ready) { $why = "the world never came up within ${Wait}s" }
elseif ($nMod -eq 0) { $why = "no 'StackIT v$Version loaded successfully' line" }
elseif (-not $edited) { $why = 'the cfg could not be edited (the keys were not found in the file BepInEx wrote)' }
$checks = @(
  @("StackIT $Version loaded on a dedicated server", ($nMod -eq 1)),
  @('the keep-stack-on-load transpiler found exactly 1 clamp to change (no warning)', ($clampWarn -eq 0)),
  @("an apply ran at start ($applied 'Applied stack' line(s) before and after the edit; 2 or more expected)", ($applied -ge 2)),
  @("the cfg edit on disk was read again by the server ($reloaded 'read again' line)", ($reloaded -ge 1)),
  @('the reloaded value is in the file (Resin:1000) and was not overwritten', ($cfgNow -match 'Stack Size Overrides = Resin:1000')),
  @("9L: 11 languages (10 built in + the Swedish override) of $Tokens tokens: $locLine", [bool]$locOk),
  @('9L: Swedish override loaded', $svOk),
  @('9L: its unknown key ignored with a warning', $unkOk),
  @('9L: broken French file skipped with a warning', $brokenWarn),
  @('9L: TEMPLATE-English.json written beside the overrides', $tmpl),
  @("0 error / exception lines naming StackIT ($($errs.Count); $($allErrs.Count - $errs.Count) other)", ($errs.Count -eq 0)),
  @("registry $RegKey exactly as before ($(if ($regKeys.Count) { "the run wrote $($regKeys -join ', '); put back" } else { 'untouched' }))", $regRestored),
  @("registry: no player setting written ($(if ($regForeign.Count) { $regForeign -join ', ' } else { 'only Unity session bookkeeping' }))", ($regForeign.Count -eq 0))
)
$nf = 0
foreach ($c in $checks) { if (-not $c[1]) { $nf++ }; Write-Output ("{0}  {1}" -f $(if ($c[1]) { 'PASS' } else { 'FAIL' }), $c[0]) }
$v = if ($nf -gt 0) { 'FAIL' } elseif ($why) { 'NOT ASSESSED' } else { 'PASS' }
Write-Output "==== VERDICT: $v  ($nf failed of $($checks.Count) checks; ready=$ready)"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output '     note: the shutdown save is not checked on Windows (the hidden server is killed); no client joined, so held stacks and weights are NOT shown here'
Write-Output "all output: $Out"
exit $(switch ($v) { 'PASS' { 0 } 'FAIL' { 1 } default { 4 } })
