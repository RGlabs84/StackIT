# run-mp.ps1 [-Keep] [-Dry] : StackIT's TWO-PARTY test on WINDOWS (Autotester Standard v2.2, section 5). Adapted from Njord's run-mp.ps1.
#
# A throwaway dedicated server (port 2640, not public, its own save folder) running StackIT, and the real Valheim client (windowed
# 1920 x 1080) joining it four times, each launch one scenario:
#   server start 1 (the client's Steam account is on the admin list)
#     admin     the server's values are in force over the client's own; they are APPLIED; a local-only setting stays the player's;
#               the server's cfg edited on disk reaches the client; the admin's own edit reaches the server; leaving gives its own back.
#   server start 2 (the admin list is EMPTY)
#     nonadmin  the same server, a player who is not an admin: its edit is refused.
#     refused   StackIT 0.3.3 (the shipped package): another version, turned away.
#     refused   no StackIT at all: turned away (StackIT is required on both ends).
# ServerSync decides all of it, so the server needs no driver: the runner edits the server's cfg file and reads it back, and talks
# to the client through small files in the run folder. Two clients on one Steam account would show the server the same id, so
# "a second player" here is the server (as in the standard).
#
# What it never touches: the Steam installs (both games are MIRRORED, BepInEx only in the copies), any Gale profile or real save
# (the driver sends its saves to <run>\client-saves), the registry (HKCU\Software\IronGate: exported before, put back after, compared),
# the real game data (AppData\LocalLow\IronGate and Steam Cloud 892970: hashed before and after). The admin ids stay in the run folder.
#
# ALWAYS through the gate, from the mod folder (a server AND a client: one heavy job):
#   powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 12G stackit-mp powershell -NoProfile -ExecutionPolicy Bypass -File tools\stackit-autotest\run-mp.ps1
# Needs: Steam running, both Valheim installs, the mod built (bin\Release\net48\StackIT.dll), the driver built, and HexiumDist\StackIT-v0.3.3.zip.
# It takes over the screen for about 10 minutes: run it only on the owner's go.
# Results: %USERPROFILE%\valheim-testbed\autotest-stackit-mp\runs\<stamp>\ . Exit 0 PASS, 1 FAIL, 2 setup error, 3 not safe to start, 4 NOT ASSESSED.
param([switch]$Keep, [switch]$Dry)
$ErrorActionPreference = "Stop"

$Here = $PSScriptRoot
$Mod = (Resolve-Path "$Here\..\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$BepZip = "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip"
$OldZip = "$Mod\HexiumDist\StackIT-v0.3.3.zip"
$SteamRoot = "C:\Program Files (x86)\Steam"
$SteamClient = "$SteamRoot\steamapps\common\Valheim"
$SteamServer = "$SteamRoot\steamapps\common\Valheim dedicated server"
$TB = "$env:USERPROFILE\valheim-testbed"
$Base = "$TB\autotest-stackit-mp"
$ClientGame = "$TB\autotest-stackit\client-game"
$ServerGame = "$Base\server-game"
$Pack = "$Base\pack"
$ModDll = "$Mod\bin\Release\net48\StackIT.dll"
$ModPdb = "$Mod\bin\Release\net48\StackIT.pdb"
$DriverDll = "$Here\bin\StackITAutoTest.dll"
$Port = 2640; $Password = "stackitmp2640"   # throwaway local test server only, not public
$Version = (Select-String "$Mod\Plugin.cs" -Pattern 'ModVersion = "([^"]+)"').Matches[0].Groups[1].Value
$Ts = Get-Date -Format yyyyMMdd-HHmmss
$W = "$Base\runs\$Ts"
$ServerCfg = "$ServerGame\BepInEx\config\wubarrk.stackit.cfg"

function Log($text) { $line = "[mp $(Get-Date -Format HH:mm:ss)] $text"; Write-Output $line; Add-Content "$W\rig.log" $line -Encoding utf8 }

# ---- preflight (nothing changes before these pass) ------------------------------------------------------------------------------------------------
foreach ($f in @($ModDll, $DriverDll, $BepZip, $OldZip, "$SteamServer\valheim_server.exe", "$SteamClient\valheim.exe")) { if (-not (Test-Path $f)) { Write-Output "missing $f"; exit 2 } }
$newer = @(Get-ChildItem $Mod -Recurse -Include *.cs, *.csproj -File | Where-Object { $_.FullName -notmatch '\\(tools|bin|obj|HexiumDist|evidence)\\' -and $_.LastWriteTime -gt (Get-Item $ModDll).LastWriteTime })
if ($newer.Count -gt 0) { Write-Output "the mod source is newer than $ModDll ($($newer[0].Name)): rebuild first"; exit 2 }
$newerDrv = @(Get-ChildItem "$Here\src" -Filter *.cs -File | Where-Object { $_.LastWriteTime -gt (Get-Item $DriverDll).LastWriteTime })
if ($newerDrv.Count -gt 0) { Write-Output "the driver source is newer than $DriverDll ($($newerDrv[0].Name)): rebuild first"; exit 2 }
if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Output "REFUSING: Steam is not running"; exit 3 }
$foreign = @(Get-Process valheim, valheim_server -ErrorAction SilentlyContinue)
if ($foreign.Count -gt 0) { Write-Output "REFUSING: a Valheim client or server is already running (pid $($foreign.Id -join ', ')): the owner may be playing, or another job is running"; exit 3 }
$used = @(Get-NetUDPEndpoint -ErrorAction SilentlyContinue | ForEach-Object LocalPort)
if ($used -contains $Port -or $used -contains ($Port + 1)) { Write-Output "REFUSING: UDP $Port or $($Port + 1) is in use"; exit 3 }
$freeMb = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1024)
if ($freeMb -lt 9000) { Write-Output "REFUSING: only $freeMb MB of RAM free (a server and a client need about 6 GB, plus the desktop)"; exit 3 }
Write-Output "StackIT $Version (sha256 $((Get-FileHash $ModDll).Hash.Substring(0,12))), driver $((Get-FileHash $DriverDll).Hash.Substring(0,12)), old package $((Get-FileHash $OldZip).Hash.Substring(0,12)), port $Port, $freeMb MB free"
if ($Dry) { exit 0 }

New-Item -ItemType Directory -Force $W, "$W\saves", "$W\client-saves", "$W\server-out" | Out-Null
Log "run $Ts"

# ---- private game copies, BepInEx -----------------------------------------------------------------------------------------------------------------
if (-not (Test-Path "$Pack\BepInExPack_Valheim")) { Expand-Archive $BepZip $Pack -Force }
$bp = "$Pack\BepInExPack_Valheim"
Expand-Archive $OldZip "$W\old-033" -Force
foreach ($pair in @(@($SteamClient, $ClientGame), @($SteamServer, $ServerGame))) {
    Log "mirroring $($pair[0]) into $($pair[1]) (first time: a few GB; afterwards only what changed)"
    robocopy $pair[0] $pair[1] /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Log "copying failed (robocopy $LASTEXITCODE)"; exit 2 }
}

function Install-Profile($game, $mode, $driver) {
    # $mode: new = this build, old = the shipped 0.3.3 package, none = no StackIT
    Copy-Item "$bp\winhttp.dll", "$bp\doorstop_config.ini" $game -Force
    if (Test-Path "$game\BepInEx") { Remove-Item "$game\BepInEx" -Recurse -Force }
    New-Item -ItemType Directory -Force "$game\BepInEx\config" | Out-Null
    Copy-Item "$bp\BepInEx\core" "$game\BepInEx\" -Recurse -Force
    Copy-Item "$bp\BepInEx\config\BepInEx.cfg" "$game\BepInEx\config\" -Force
    if ($mode -ne 'none') {
        New-Item -ItemType Directory -Force "$game\BepInEx\plugins\Wubarrk-StackIT" | Out-Null
        if ($mode -eq 'new') { Copy-Item $ModDll, $ModPdb "$game\BepInEx\plugins\Wubarrk-StackIT\" -Force }
        else { Copy-Item "$W\old-033\plugins\*" "$game\BepInEx\plugins\Wubarrk-StackIT\" -Force }
    }
    if ($driver) { New-Item -ItemType Directory -Force "$game\BepInEx\plugins\StackITAutoTest" | Out-Null; Copy-Item $DriverDll "$game\BepInEx\plugins\StackITAutoTest\" -Force }
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
function Write-ServerCfg {
    # the server's own values: Resin:1000, everything else default (Stack Multiplier 3). Verbose Logging on, so its log shows applies.
    [IO.File]::WriteAllText($ServerCfg, "[1 - General]`n`nVerbose Logging = true`n`n[2 - Settings]`n`nStack Size Overrides = Resin:1000`n", $utf8)
}
function Write-ClientCfg($scenario) {
    $cfg = "$ClientGame\BepInEx\config\wubarrk.stackit.cfg"
    if ($scenario -eq 'admin') {
        # the client's OWN values differ from the server's: the server's must win, except the local-only key
        [IO.File]::WriteAllText($cfg, "[2 - Settings]`n`nStack Multiplier = 10`n`n[7 - Pickup]`n`nHarvest All Modifier = LeftControl`n", $utf8)
    }
}

# ---- the Steam account(s) on this machine become the throwaway server's admins (admin scenario only); the ids are never printed ------------------
$vdf = "$SteamRoot\config\loginusers.vdf"
$ids = @(); if (Test-Path $vdf) { $ids = @([regex]::Matches((Get-Content $vdf -Raw), '"(\d{17})"') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) }
Log "admin list for the first server start: $($ids.Count) account(s); for the second: none"

# ---- safety baseline: the real game data and the registry -----------------------------------------------------------------------------------------
$RealData = @("$env:USERPROFILE\AppData\LocalLow\IronGate") + @(Get-ChildItem "$SteamRoot\userdata" -Directory -ErrorAction SilentlyContinue | ForEach-Object { "$($_.FullName)\892970" } | Where-Object { Test-Path $_ })
function Hash-Real { $rows = foreach ($d in $RealData) { if (Test-Path $d) { Get-ChildItem $d -Recurse -File -Force -ErrorAction SilentlyContinue | ForEach-Object { "$((Get-FileHash $_.FullName -ErrorAction SilentlyContinue).Hash)  $($_.FullName)" } } }; @($rows | Sort-Object) }
$realBefore = Hash-Real
$realBefore | Set-Content "$W\real-data-before.txt"
$RegKey = "HKCU\Software\IronGate"
$hadReg = $false
cmd /c "reg query `"$RegKey`" >nul 2>&1"
if ($LASTEXITCODE -eq 0) { cmd /c "reg export `"$RegKey`" `"$W\registry-before.reg`" /y >nul 2>&1"; $hadReg = $true }
Log "safety baseline: $($realBefore.Count) real game-data file(s) hashed; registry $RegKey $(if ($hadReg) { 'exported' } else { 'absent' })"

# ---- server and client ----------------------------------------------------------------------------------------------------------------------------
$script:server = $null; $script:client = $null; $script:serverLog = $null
$MpVars = "SteamAppId", "STACKIT_AUTOTEST_OUT", "STACKIT_AUTOTEST_TIMEOUT", "STACKIT_AUTOTEST_SAVEDIR", "STACKIT_MP_TARGET", "STACKIT_MP_PASSWORD", "STACKIT_MP_SCENARIO", "STACKIT_MP_STATE", "STACKIT_EXPECT_VERSION"
function Clear-MpEnv { foreach ($v in $MpVars) { Remove-Item "Env:\$v" -ErrorAction SilentlyContinue } }

function Start-Server($label, [bool]$withAdmins) {
    Clear-MpEnv
    Install-Profile $ServerGame 'new' $false
    Write-ServerCfg
    Set-Content "$W\saves\adminlist.txt" $(if ($withAdmins) { $ids } else { @() }) -Encoding ascii
    $env:SteamAppId = "892970"
    $logFile = "$W\server-console-$(Get-Date -Format HHmmss).log"
    $script:serverLog = $logFile
    $script:server = Start-Process "$ServerGame\valheim_server.exe" -WorkingDirectory $ServerGame -PassThru -WindowStyle Hidden -ArgumentList @(
        "--doorstop-enabled", "true", "--doorstop-target-assembly", "`"$ServerGame\BepInEx\core\BepInEx.Preloader.dll`"",
        "-nographics", "-batchmode", "-name", "StackITMP", "-port", "$Port", "-world", "StackITMP", "-password", $Password,
        "-public", "0", "-savedir", "`"$W\saves`"", "-saveinterval", "1800", "-logFile", "`"$logFile`"")
    Clear-MpEnv
    $t0 = Get-Date
    while (-not $script:server.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt 400) {
        Start-Sleep -Seconds 2
        if (Select-String -Path $logFile -Pattern "Opened Steam server|Game server connected" -Quiet -ErrorAction SilentlyContinue) {
            Start-Sleep -Seconds 6
            Log "server up ($label, admins: $(if ($withAdmins) { $ids.Count } else { 0 })), pid $($script:server.Id), after $([int]((Get-Date) - $t0).TotalSeconds) s"
            return $true
        }
    }
    Log "server ($label) did not open for joins; see $logFile"
    return $false
}

function Stop-Server {
    if (-not $script:server -or $script:server.HasExited) { return }
    # a hidden Windows server cannot be sent Ctrl+C and nothing here depends on its save: it is stopped
    Stop-Process -Id $script:server.Id -Force; Start-Sleep -Seconds 4
    Copy-Item "$ServerGame\BepInEx\LogOutput.log" "$W\server-out\LogOutput-$(Get-Date -Format HHmmss).log" -ErrorAction SilentlyContinue
    Log "server stopped"
}

function Server-Overrides { try { $t = [IO.File]::ReadAllText($ServerCfg); if ($t -match '(?m)^Stack Size Overrides = (.*)$') { return $Matches[1].Trim() } } catch { }; return "(unreadable)" }

# The client and the runner talk through files in $State. The client says "ready-edit-N"; the runner does the server side and answers.
function Serve($State) {
    if ((Test-Path "$State\ready-edit-1.txt") -and -not (Test-Path "$State\edited-1.txt")) {
        $t = [IO.File]::ReadAllText($ServerCfg)
        [IO.File]::WriteAllText($ServerCfg, [regex]::Replace($t, '(?m)^Stack Size Overrides = .*$', 'Stack Size Overrides = Resin:2000'), $utf8)
        Set-Content "$State\edited-1.txt" "1"; Log "edited the server's cfg on disk: Resin:1000 -> Resin:2000"
    }
    foreach ($pair in @(@('2', '300'), @('3', '555'))) {
        $n = $pair[0]; $val = $pair[1]
        if ((Test-Path "$State\ready-edit-$n.txt") -and -not (Test-Path "$State\saw-$val.txt")) {
            $saw = 'no'
            for ($i = 0; $i -lt 12; $i++) { if ((Server-Overrides) -eq "Resin:$val") { $saw = 'yes'; break }; Start-Sleep -Seconds 1 }
            Set-Content "$State\saw-$val.txt" $saw; Log "the client's edit Resin:$val : the server's cfg took it = $saw (now '$(Server-Overrides)')"
        }
    }
}

function Run-Client($session, $scenario, $mode, $attempt = 1) {
    $O = "$W\client-$session"; $State = "$W\state-$session"
    New-Item -ItemType Directory -Force $O, $State | Out-Null
    # the previous client must be completely gone: a launch straight after one has hung at start (client 3 of the first run, 15 minutes)
    for ($i = 0; $i -lt 24 -and @(Get-Process valheim -ErrorAction SilentlyContinue).Count -gt 0; $i++) { Start-Sleep -Seconds 5 }
    Remove-Item "$O\*" -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item "$State\*" -Force -ErrorAction SilentlyContinue
    Clear-MpEnv
    Install-Profile $ClientGame $mode $true
    Write-ClientCfg $scenario
    $env:SteamAppId = "892970"; $env:STACKIT_AUTOTEST_OUT = $O; $env:STACKIT_AUTOTEST_TIMEOUT = "700"; $env:STACKIT_AUTOTEST_SAVEDIR = "$W\client-saves"
    $env:STACKIT_MP_TARGET = "127.0.0.1:$Port"; $env:STACKIT_MP_PASSWORD = $Password; $env:STACKIT_MP_SCENARIO = $scenario; $env:STACKIT_MP_STATE = $State
    $env:STACKIT_EXPECT_VERSION = $Version
    $script:client = Start-Process "$ClientGame\valheim.exe" -WorkingDirectory $ClientGame -PassThru -ArgumentList @(
        "--doorstop-enabled", "true", "--doorstop-target-assembly", "`"$ClientGame\BepInEx\core\BepInEx.Preloader.dll`"",
        "-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080", "-logFile", "`"$O\Player.log`"")
    Clear-MpEnv
    Log "client $session = $scenario ($mode) (pid $($script:client.Id); a Valheim window opens)"
    $t0 = Get-Date; $doneAt = $null
    $hung = $false
    while (-not $script:client.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt 900) {
        Serve $State
        if (-not $doneAt -and (Test-Path "$O\done.txt")) { $doneAt = Get-Date }
        if ($doneAt -and ((Get-Date) - $doneAt).TotalSeconds -gt 90) { break }
        # a healthy client writes driver.log within a minute or two; none after 5 minutes means the game itself never started
        if (-not (Test-Path "$O\driver.log") -and ((Get-Date) - $t0).TotalSeconds -gt 300) { $hung = $true; break }
        Start-Sleep -Seconds 2
    }
    if (-not $script:client.HasExited) {
        Log "client $session still up: stopping it"
        $script:client.CloseMainWindow() | Out-Null
        if (-not $script:client.WaitForExit(20000)) { $script:client.Kill(); $script:client.WaitForExit(10000) | Out-Null }
    }
    $script:client = $null
    for ($i = 0; $i -lt 6 -and @(Get-Process valheim -ErrorAction SilentlyContinue).Count -gt 0; $i++) { Start-Sleep -Seconds 5 }
    if ($hung -and $attempt -lt 2) { Log "client $session never started (no driver.log in 5 minutes): trying once more"; Run-Client $session $scenario $mode ($attempt + 1); return }
    Copy-Item "$ClientGame\BepInEx\LogOutput.log" "$O\" -ErrorAction SilentlyContinue
    $first = if (Test-Path "$O\results.txt") { (Get-Content "$O\results.txt" -TotalCount 1) } else { "no results" }
    Log "    $first"
}

# the server's own refusal line for a client that was turned away (ServerSync's, read from the server's log files)
function Refusal-Hits {
    $files = @($script:serverLog, "$ServerGame\BepInEx\LogOutput.log") | Where-Object { $_ -and (Test-Path $_) }
    @(foreach ($f in $files) { Select-String -Path $f -Pattern "Disconnect: The client .*StackIT" -ErrorAction SilentlyContinue })
}
# a client counts as turned away only if it left a NEW refusal line: the count must go up (client 4 must not borrow client 3's line)
function Refusal-Since($before) {
    $hits = @(Refusal-Hits)
    if ($hits.Count -gt $before) { return ($hits[-1].Line -replace '\(.*?\)', '(client)') }
    return $null
}

$script:rig = @()
$ranToEnd = $false
try {
    if (-not (Start-Server "first start, the client's account is an admin" $true)) { throw "server did not start" }
    Run-Client 1 'admin' 'new'
    Stop-Server

    if (-not (Start-Server "second start, no admins" $false)) { throw "server did not restart" }
    Run-Client 2 'nonadmin' 'new'
    $b3 = @(Refusal-Hits).Count
    Run-Client 3 'refused' 'old'
    $l3 = Refusal-Since $b3
    $script:rig += "$(if ($l3) { 'PASS' } else { 'FAIL' })  [rig] the server's own log shows StackIT turning away the 0.3.3 client: $(if ($l3) { $l3.Trim() } else { 'no new refusal line' })"
    $b4 = @(Refusal-Hits).Count
    Run-Client 4 'refused' 'none'
    $l4 = Refusal-Since $b4
    $script:rig += "$(if ($l4) { 'PASS' } else { 'FAIL' })  [rig] the server's own log shows StackIT turning away a client with no StackIT: $(if ($l4) { $l4.Trim() } else { 'no new refusal line' })"
    Stop-Server
    $ranToEnd = $true
}
catch { Log "stopped early: $($_.Exception.Message)" }
finally {
    $ErrorActionPreference = "Continue"
    if ($script:client -and -not $script:client.HasExited) { $script:client.Kill() }
    if ($script:server -and -not $script:server.HasExited) { Stop-Server }
    Clear-MpEnv
    Install-Profile $ClientGame 'new' $false    # leave the shared client copy without a test cfg behind
    Remove-Item "$ClientGame\BepInEx\config\wubarrk.stackit.cfg" -ErrorAction SilentlyContinue
    if ($hadReg) {
        cmd /c "reg export `"$RegKey`" `"$W\registry-after-run.reg`" /y >nul 2>&1"
        cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"
        cmd /c "reg import `"$W\registry-before.reg`" >nul 2>&1"
        cmd /c "reg export `"$RegKey`" `"$W\registry-restored.reg`" /y >nul 2>&1"
        $regOk = -not (Compare-Object (Get-Content "$W\registry-before.reg") (Get-Content "$W\registry-restored.reg"))
    } else {
        cmd /c "reg query `"$RegKey`" >nul 2>&1"; if ($LASTEXITCODE -eq 0) { cmd /c "reg delete `"$RegKey`" /f >nul 2>&1" }
        $regOk = $true
    }
    $realAfter = Hash-Real
    $realAfter | Set-Content "$W\real-data-after.txt"
    $realDiff = @(Compare-Object $realBefore $realAfter | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" })
}

# ---- the verdict: FAIL > NOT ASSESSED > PASS, with the denominator ---------------------------------------------------------------------------------
$Res = "$W\results.txt"
$names = @{ "client-1" = "admin"; "client-2" = "nonadmin"; "client-3" = "refused: 0.3.3"; "client-4" = "refused: no StackIT" }
$rows = foreach ($s in "client-1", "client-2", "client-3", "client-4") {
    if (Test-Path "$W\$s\results.txt") { Get-Content "$W\$s\results.txt" -Encoding utf8 | Where-Object { $_ -match '^(PASS|FAIL|INFO|WARN)' } | ForEach-Object { $_ -replace '^(PASS|FAIL|INFO|WARN)(\s+)', "`$1`$2[$($names[$s])] " } }
}
$rows += $script:rig
$rows += "$(if ($regOk) { 'PASS' } else { 'FAIL' })  [rig] the game's registry settings ($RegKey) are exactly as before"
$rows += "$(if ($realDiff.Count -eq 0) { 'PASS' } else { 'FAIL' })  [rig] the real game data ($($realBefore.Count) file(s)) is byte-identical before and after$(if ($realDiff.Count) { ': SAFETY VIOLATION ' + (($realDiff | Select-Object -First 3) -join ' | ') })"
$rows | Set-Content $Res -Encoding utf8
$nPass = @($rows | Where-Object { $_ -match '^PASS' }).Count
$nFail = @($rows | Where-Object { $_ -match '^FAIL' }).Count
$why = ""
function Has($file, $text) { (Test-Path $file) -and (Select-String -Path $file -SimpleMatch $text -Quiet) }
if (-not $ranToEnd) { $why = "the run stopped early (see rig.log)" }
elseif (-not (Has "$W\client-1\results.txt" "M6b")) { $why = "the admin session never reached leaving the server (M6)" }
elseif (-not (Has "$W\client-1\results.txt" "M4")) { $why = "the admin session's cfg-on-disk check (M4) did not run" }
elseif (-not (Has "$W\client-2\results.txt" "N2")) { $why = "the non-admin session never reached its edit (N2)" }
elseif (-not (Has "$W\client-3\results.txt" "turned this client away")) { $why = "the 0.3.3 client's refusal was not recorded" }
elseif (-not (Has "$W\client-4\results.txt" "turned this client away")) { $why = "the no-StackIT client's refusal was not recorded" }
$nErr = 0
foreach ($f in @(Get-ChildItem "$W\client-1\LogOutput.log", "$W\client-2\LogOutput.log", "$W\server-out\LogOutput-*.log" -ErrorAction SilentlyContinue)) {
    $hits = @(Select-String -Path $f.FullName -Pattern '\[(Error|Fatal)|Exception' | Where-Object { $_.Line -notmatch 'RESULT' -and $_.Line -match '(?i)stackit' })
    $nErr += $hits.Count
    $hits | Select-Object -First 5 | ForEach-Object { "    $($f.Directory.Name)\$($f.Name): $($_.Line)" }
}
Get-Content $Res -Encoding utf8
$v = if ($nFail -gt 0 -or $nErr -gt 0) { "FAIL" } elseif ($why) { "NOT ASSESSED" } else { "PASS" }
Write-Output ""
Write-Output "==== VERDICT: $v  ($nPass pass, $nFail fail of $($nPass + $nFail) checks; $nErr StackIT error lines across the client and server logs)"
Write-Output "     StackIT $Version, DLL sha256 $((Get-FileHash $ModDll).Hash.Substring(0,12))"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output "all output: $W"
Add-Content $Res "VERDICT: $v" -Encoding utf8
if (-not $Keep) { Remove-Item "$W\client-saves" -Recurse -Force -ErrorAction SilentlyContinue }
exit $(switch ($v) { "PASS" { 0 } "FAIL" { 1 } default { 4 } })
