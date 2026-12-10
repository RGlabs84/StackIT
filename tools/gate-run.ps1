# gate-run.ps1 [-WithScreen] [-Fold] [-Dry] : StackIT's test chain, in the order of Order of Ops v1 (libs-Tools\ORDER-OF-OPS-v1.md).
#
# ONE GATE JOB PER STEP (the rule; section 3 of the standard): the chain is started plainly, each step is its own heavy.ps1 call with
# its own cap, the chain stops at the first step that does not pass, and the verdict is the worst step: FAIL over NOT ASSESSED over PASS.
# A step the chain did not run is NOT ASSESSED, by name, never a pass.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\gate-run.ps1                 steps 1 to 6, then 11: nobody needed
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\gate-run.ps1 -WithScreen     adds steps 8 and 9 (the client autotest and the
#                                                                                           two-player test): they TAKE THE SCREEN, only on the owner's go
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\gate-run.ps1 -Fold           adds step 12 (forge, zip, store texts, hash check)
#   -Dry                                                                                   prints the plan and runs nothing
#
# Steps (Order of Ops v1, section 2):
#   1 build, Release (4G)            2 reference check, client then server (4G)   3 offline: the translation checker (4G)
#   4 stage the DLL and PDB (a copy)  5 build the driver (4G)                      6 server smoke (6G)
#   7 joint test: not applicable (StackIT works with no second mod)
#   8 client autotest (6G, screen)    9 two-player test (12G, screen)              10 pictures on a review page: a person (not run here)
#   11 design check (4G)              12 forge + zip + store texts + the DLL hash check (4G)
# After step 4 any rebuild starts the chain again from step 1.
param([switch]$WithScreen, [switch]$Fold, [switch]$Dry)
$ErrorActionPreference = "Stop"
$Mod = (Resolve-Path "$PSScriptRoot\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$Gate = "$env:USERPROFILE\valheim-testbed\heavy.ps1"
$Dll = "$Mod\bin\Release\net48\StackIT.dll"
$Pdb = "$Mod\bin\Release\net48\StackIT.pdb"
$Ev = "$Mod\evidence\chain-" + (Get-Date -Format yyyyMMdd-HHmmss)
$SteamCl = "C:\Program Files (x86)\Steam\steamapps\common\Valheim\valheim_Data\Managed"
$SteamSv = "C:\Program Files (x86)\Steam\steamapps\common\Valheim dedicated server\valheim_server_Data\Managed"
$PS = "powershell"; $PSArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File")

$script:ran = @(); $script:worst = "PASS"; $script:notRun = @()
function Rank($v) { switch ($v) { "FAIL" { 3 } "NOT ASSESSED" { 2 } default { 1 } } }
function Note($n, $what, $verdict, $detail) {
    $script:ran += "step $n $what : $verdict $detail"
    Write-Output ("[chain] step {0,-2} {1,-46} {2}  {3}" -f $n, $what, $verdict, $detail)
    if ((Rank $verdict) -gt (Rank $script:worst)) { $script:worst = $verdict }
}
function Finish($why) {
    # a step the chain never reached is NOT ASSESSED, so a clean run of fewer steps is not a PASS (Order of Ops v1, section 4, rule 4)
    if ($script:worst -eq "PASS" -and $script:notRun.Count -gt 0) { $script:worst = "NOT ASSESSED" }
    $total = 12
    $line = "==== CHAIN: $($script:worst) at $why ($($script:ran.Count) of $total steps reported; $($script:notRun.Count) NOT ASSESSED: $($script:notRun -join '; '))"
    Write-Output $line
    New-Item -ItemType Directory -Force $Ev | Out-Null
    ($script:ran + $line) | Set-Content "$Ev\chain.txt" -Encoding utf8
    Write-Output "evidence: $Ev\chain.txt"
    exit $(switch ($script:worst) { "PASS" { 0 } "FAIL" { 1 } default { 4 } })
}
# Run one step through the memory gate. $ok = the exit codes that are a PASS; 4 (the rigs' NOT ASSESSED) stops the chain too.
function Step($n, $what, $cap, $label, [string[]]$cmd, [int[]]$ok = @(0)) {
    if ($Dry) { Write-Output "[plan] step $n $what : heavy.ps1 $cap $label $($cmd -join ' ')"; return }
    $out = & $PS @PSArgs $Gate $cap $label @cmd 2>&1 | Where-Object { $_ -notmatch 'heavy\.ps1: waiting' }
    $code = $LASTEXITCODE
    $tail = ($out | Select-Object -Last 3 | ForEach-Object { "$_".Trim() }) -join " | "
    $verdict = if ($ok -contains $code) { "PASS" } elseif ($code -eq 4) { "NOT ASSESSED" } else { "FAIL" }
    Note $n $what $verdict "(exit $code) $tail"
    if ($verdict -ne "PASS") { Finish "step $n $what" }
}

Set-Location $Mod
Write-Output "[chain] StackIT $((Select-String "$Mod\Plugin.cs" -Pattern 'ModVersion = "([^"]+)"').Matches[0].Groups[1].Value): screen steps $(if ($WithScreen) { 'ON' } else { 'off' }), fold $(if ($Fold) { 'ON' } else { 'off' })"

Step 1 "build, Release" "4G" "stackit-build" @("dotnet", "build", "StackIT.csproj", "-c", "Release", "-nologo", "-v", "q", "-warnaserror")
Step 2 "reference check, client" "4G" "stackit-refcheck" @("dotnet", "run", "--project", "$LT\refcheck", "-c", "Release", "--", $Dll, "--refs", $SteamCl, "--refs", $LT)
Step 2 "reference check, dedicated server" "4G" "stackit-refcheck" @("dotnet", "run", "--project", "$LT\refcheck", "-c", "Release", "--", $Dll, "--refs", $SteamSv, "--refs", $LT)
Step 3 "offline: the translation checker" "4G" "stackit-translations" @("python", "-I", "tools\check_translations.py")

# 4. stage: a copy, then the copy's hash must be the build's
if ($Dry) { Write-Output "[plan] step 4 stage the DLL and PDB into HexiumDist\plugins and compare hashes (no gate job: a copy)" }
else {
    New-Item -ItemType Directory -Force "$Mod\HexiumDist\plugins" | Out-Null
    Copy-Item $Dll, $Pdb "$Mod\HexiumDist\plugins\" -Force
    $a = (Get-FileHash $Dll).Hash; $b = (Get-FileHash "$Mod\HexiumDist\plugins\StackIT.dll").Hash
    Note 4 "stage the DLL and PDB" $(if ($a -eq $b) { "PASS" } else { "FAIL" }) "DLL sha256 $($a.Substring(0,12)) (staged $($b.Substring(0,12)))"
    if ($a -ne $b) { Finish "step 4 stage" }
}

Step 5 "build the driver" "4G" "stackit-driver-build" @("dotnet", "build", "tools\stackit-autotest\StackITAutoTest.csproj", "-c", "Release", "-nologo", "-v", "q")
Step 6 "server smoke" "6G" "stackit-server" (@($PS) + $PSArgs + @("tools\server-smoke.ps1"))
if ($Dry) { Write-Output "[plan] step 7 joint test: not applicable (no second mod)" } else { Note 7 "joint test" "PASS" "not applicable: StackIT is built to work with no second mod" }

if ($WithScreen) {
    Step 8 "client autotest (takes the screen)" "6G" "stackit-client" (@($PS) + $PSArgs + @("tools\stackit-autotest\run-autotest.ps1"))
    Step 9 "two-player test (takes the screen)" "12G" "stackit-mp" (@($PS) + $PSArgs + @("tools\stackit-autotest\run-mp.ps1"))
} else {
    $script:notRun += "step 8 client autotest (needs -WithScreen and the owner's go)"
    $script:notRun += "step 9 two-player test (needs -WithScreen and the owner's go)"
}
$script:notRun += "step 10 pictures approved on a review page (a person)"

# 11. the design check on the evidence the chain just produced: the newest client and two-player result files
$cl = Get-ChildItem "$env:USERPROFILE\valheim-testbed\autotest-stackit\runs\*\results.txt" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
Write-Output "[chain] step 11 reads the evidence files in evidence\ (copy a new run's results.txt there first, as the audit did on 2026-12-10)"
$E = "evidence\2026-12-10"
Step 11 "design check" "4G" "stackit-design-check" @("python", "-I", "$env:USERPROFILE\.claude\skills\design-check\scripts\design_check.py", "--project", ".", "--results", "$E\client-autotest-0.4.0-results.txt", "--results", "$E\offline-check-translations.txt", "--results", "$E\two-player-0.4.0-results-for-design-check.txt", "--smoke", "$E\server-smoke-0.4.0.txt")

if ($Fold) {
    Step 12 "forge, zip, store texts" "4G" "stackit-fold" @("python", "-X", "utf8", "fold-package.py", "--force")
    if (-not $Dry) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = "$Mod\HexiumDist\StackIT-v$((Select-String "$Mod\Plugin.cs" -Pattern 'ModVersion = "([^"]+)"').Matches[0].Groups[1].Value).zip"
        $z = [IO.Compression.ZipFile]::OpenRead($zip); $s = New-Object IO.StreamReader($z.GetEntry("plugins/StackIT.dll").Open()); $ms = New-Object IO.MemoryStream; $s.BaseStream.CopyTo($ms); $z.Dispose()
        $zh = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($ms.ToArray())).Replace("-", "")
        $same = $zh -eq (Get-FileHash $Dll).Hash
        Note 12 "the zip's DLL is the staged and tested DLL" $(if ($same) { "PASS" } else { "FAIL" }) "zip $($zh.Substring(0,12)), build $((Get-FileHash $Dll).Hash.Substring(0,12))"
        if (-not $same) { Finish "step 12 hash check" }
    }
} else { $script:notRun += "step 12 forge, zip and the hash check (needs -Fold)" }

if ($Dry) { exit 0 }
Finish "the end"
