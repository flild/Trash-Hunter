[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^Check(?:LY160|LY190|LY210|LY2[23]0(?:English)?|LY1[78]0(?:English)?|LY060(?:English)?|FD010(?:Cart)?|FD020(?:Save)?|FD030(?:Backpack|Cart)|FD040(?:Workbench)?|FD050(?:Waist|Backpack|Cart)|FD060(?:Workbench(?:English)?|Salvage)|FD070Economy|FD080(?:Evening|Morning)|FD090Travel|FD100Notice(?:English)?|FD120(?:Home(?:English)?|Start)|FD130Kiosk|FD140Workbench(?:English)?|FD150Water|FD160Grime|FD170Hose|FD180Wash|FD190Tea|FD200(?:Starter|Alternate)|FD210(?:Starter|Service|Workshop|Residential|Cart)|FD220Lava|FD230|FD240(?:Recovery)?|ShapedWaist|ShapedBackpack|ShapedCatalog|ItemTest(?:Wash)?|YardContainer(?:Service|Workshop|Crows|Residential(?:Move|Argument|ArgumentMove)?)|ITM\d{3,}(?:[A-Z][A-Za-z]*)?|GP010(?:Yard|Workshop|Training)|GP020(?:Workshop|English)|GP030(?:Residential|Workshop)|GP040(?:Move|Workshop|PickedOver|Lead)|GP050(?:Cart|Yards|Cargo)|GP060(?:Intro|Cart|HomeEnglish)|GP070(?:Survival|Yards)|GP080Health(?:English)?|GP090Shop(?:English)?|GP100Debt(?:English|Calls)?|GP110(?:Home(?:English)?|Paint)|GP120Appliances(?:English)?|GP130Placement|GP140(?:Workbench|ItemTest)|GP150(?:Salvage|Search)|SO010|SO020(?:Cash(?:Home)?|Jewelry|Skip)|SO030(?:Intact|Used|Torn)|SO040(?:Loss|Win|Jackpot)|SO050(?:English)?|SO060|SO070|SO080|SO090(?:English)?|SO100(?:English)?|SO110(?:English)?|SO120(?:English)?|SO130(?:English)?|SO140(?:Repair|English)?|SO150(?:Power|English)?|SO160(?:English)?|SO170|SO180)$')]
    [string] $Check,

    [ValidateSet('route', 'resume')]
    [string[]] $Phases = @('route', 'resume'),

    [int] $RunTimeoutSeconds = 55,

    [int] $SetupTimeoutSeconds = 30
)

$ErrorActionPreference = 'Stop'
$projectPath = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$pipeline = @('--caller', 'plugin', '--skill', 'unity-pipeline', '--project-path', $projectPath, '--format', 'json')
$originalBackground = $null
$consoleAtStart = $null
$scriptOriginalAutoTick = $null
$scriptOriginalAutoTickInterval = 16
$script:startedByRunner = $false
$script:inputCaptured = $false
$preparedByRunner = $false
$cleanupErrors = @()
$outputDirectory = Join-Path $projectPath ('Logs\ItemRoutes\' + $Check + '-' + [Guid]::NewGuid().ToString('N'))

if (($Phases -join ',') -notin @('route', 'route,resume')) {
    throw 'Use route or route,resume in that order. Resume uses the slot created by this invocation.'
}

function Invoke-Pipeline {
    param([Parameter(Mandatory = $true)][string[]] $Arguments)
    $separator = [Array]::IndexOf($Arguments, '--')
    if ($separator -lt 0) {
        $output = & unity command @Arguments @pipeline
    }
    else {
        $command = $Arguments[0..($separator - 1)]
        $parameters = if ($separator -lt ($Arguments.Length - 1)) { $Arguments[($separator + 1)..($Arguments.Length - 1)] } else { @() }
        $output = & unity command @command @pipeline -- @parameters
    }
    $exitCode = $LASTEXITCODE
    if (Test-Path -LiteralPath $outputDirectory) {
        Add-Content -LiteralPath (Join-Path $outputDirectory 'commands.log') -Encoding UTF8 -Value (
            "unity command $($Arguments -join ' ')`nexit=$exitCode`n$($output -join [Environment]::NewLine)")
    }
    if ($exitCode -ne 0) {
        throw "Unity command failed (exit $exitCode): unity command $($Arguments -join ' ')`n$($output -join [Environment]::NewLine)"
    }
    return ($output -join [Environment]::NewLine)
}

function Invoke-Entry {
    param([Parameter(Mandatory = $true)][string] $Entry, [int] $Timeout = $SetupTimeoutSeconds)
    if ($Check -eq 'CheckSO180' -and $Entry -in 'PrepareRoute','Restore','StartOpening') {
        $file = 'CheckFD200Opening'
        return Invoke-Pipeline @('script', 'run', '--', '--file', "AgentScripts/Verification/$file.cs", '--entry', "CheckSO180Opening.$Entry", '--timeout', "$Timeout")
    }
    $file = if ($Check.StartsWith('CheckLY060')) { 'CheckSO070' } elseif ($Check.StartsWith('CheckYardContainer') -or ($Check.StartsWith('CheckFD210') -and $Check -ne 'CheckFD210Starter')) { 'CheckYardContainer' } elseif ($Check.StartsWith('CheckFD200') -or $Check -in 'CheckFD210Starter','CheckFD240','CheckFD240Recovery') { 'CheckFD200Opening' } elseif ($Check -in 'CheckItemTestWash','CheckFD160Grime','CheckFD170Hose','CheckFD180Wash','CheckFD190Tea','CheckFD230','CheckSO010','CheckSO060','CheckSO070','CheckSO080','CheckSO170','CheckSO180') { $Check } elseif ($Check.StartsWith('CheckSO150')) { 'CheckSO150' } elseif ($Check.StartsWith('CheckSO140') -or $Check.StartsWith('CheckSO160')) { 'CheckSO140' } elseif ($Check.StartsWith('CheckSO130')) { 'CheckSO130' } elseif ($Check.StartsWith('CheckSO120')) { 'CheckSO120' } elseif ($Check.StartsWith('CheckSO110')) { 'CheckSO110' } elseif ($Check.StartsWith('CheckSO100')) { 'CheckSO100' } elseif ($Check.StartsWith('CheckSO090')) { 'CheckSO090' } elseif ($Check.StartsWith('CheckSO020')) { 'CheckSO020' } elseif ($Check.StartsWith('CheckSO030') -or $Check.StartsWith('CheckSO040') -or $Check.StartsWith('CheckSO050')) { 'CheckSO030' } elseif ($Check -eq 'CheckFD070Economy') { 'CheckFD070Economy' } elseif ($Check.StartsWith('CheckFD060') -or $Check -in 'CheckGP140Workbench','CheckGP150Salvage','CheckGP150Search','CheckFD040Workbench','CheckFD220Lava') { 'VerifyWorkbench' } elseif ($Check -eq 'CheckGP050Cargo') { 'CheckGP050Cargo' } elseif ($Check.StartsWith('CheckGP050') -or $Check -in 'CheckGP060Cart','CheckGP060HomeEnglish','CheckFD010Cart') { 'CheckGP050Cart' } elseif ($Check.StartsWith('CheckShaped') -or $Check.StartsWith('CheckFD030') -or $Check.StartsWith('CheckFD050')) { 'CheckShapedInventory' } elseif ($Check -eq 'CheckItemTest' -or $Check.StartsWith('CheckFD') -or $Check.StartsWith('CheckGP') -or $Check -in 'CheckLY160','CheckLY170','CheckLY170English','CheckLY180','CheckLY180English','CheckLY190','CheckLY210','CheckLY220','CheckLY220English','CheckLY230','CheckLY230English' -or $Check -in 'CheckITM410','CheckITM420','CheckITM430') { 'CheckPileRoute' } else { 'CheckItemRoute' }
    Invoke-Pipeline @('script', 'run', '--', '--file', "AgentScripts/Verification/$file.cs", '--entry', "$Check.$Entry", '--timeout', "$Timeout")
}

function Wait-Editor {
    & unity status --until-ready --timeout 45 --project-path $projectPath --format json | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Unity Editor did not become ready.' }
}

function Stop-RunnerPlayMode {
    if ($script:startedByRunner) {
        $status = (Invoke-Pipeline @('editor', 'status') | ConvertFrom-Json)
        if ($status.playMode -ne 'stopped') {
            Invoke-Pipeline @('editor.playmode', 'stop') | Out-Null
            Wait-Editor
        }
        $script:startedByRunner = $false
    }
    if ($script:inputCaptured) {
        Invoke-Pipeline @('script', 'run', '--', '--file', 'AgentScripts/Verification/ReadVerificationState.cs', '--entry', 'ReadVerificationState.RestoreInput') | Out-Null
        $script:inputCaptured = $false
    }
}

function Start-RunnerPlayMode {
    Invoke-Pipeline @('editor', 'set_auto_tick', '--', '--enabled', 'true', '--persist', 'false') | Out-Null
    Invoke-Pipeline @('editor.playmode', 'set_run_in_background', '--', '--enabled', 'true') | Out-Null
    $script:inputCaptured = $true
    Invoke-Pipeline @('script', 'run', '--', '--file', 'AgentScripts/Verification/ReadVerificationState.cs', '--entry', 'ReadVerificationState.CaptureInput') | Out-Null
    $script:startedByRunner = $true
    Invoke-Pipeline @('editor.playmode', 'start') | Out-Null
    Wait-Editor

    $frame = (Invoke-Pipeline @('script', 'run', '--', '--file', 'AgentScripts/Verification/ReadVerificationState.cs', '--entry', 'ReadVerificationState.Frames', '--timeout', '18') | ConvertFrom-Json)
    if ($frame.result.frames -lt 1) {
        throw "Play Mode started but no frames advanced: $($frame | ConvertTo-Json -Compress)"
    }
}

try {
    $editor = (Invoke-Pipeline @('editor', 'status') | ConvertFrom-Json)
    if ($editor.playMode -ne 'stopped') {
        throw "Refusing to interfere with an existing Play Mode session (state: $($editor.playMode)). Stop it deliberately, then rerun."
    }

    $originalBackground = [bool]$editor.runInBackground
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
    $consoleAtStart = Invoke-Pipeline @('console', 'status') | ConvertFrom-Json
    $tickResponse = Invoke-Pipeline @('script', 'run', '--', '--file', 'AgentScripts/Verification/ReadVerificationState.cs', '--entry', 'ReadVerificationState.AutoTick') | ConvertFrom-Json
    $tickState = $tickResponse.result
    if ($null -eq $tickState.enabled -or $null -eq $tickState.intervalMs) {
        throw 'Pipeline auto-tick state could not be read. Check the installed package API.'
    }
    $scriptOriginalAutoTick = [bool]$tickState.enabled
    $scriptOriginalAutoTickInterval = [int]$tickState.intervalMs
    Invoke-Pipeline @('editor', 'set_auto_tick', '--', '--enabled', 'true', '--persist', 'false') | Out-Null

    foreach ($phase in $Phases) {
        if ($phase -eq 'route') {
            $preparedByRunner = $true
            $prepare = Invoke-Entry -Entry 'PrepareRoute'
            $prepareResult = $prepare | ConvertFrom-Json
            if ($prepareResult.diagnostics.Count -gt 0) { throw "PrepareRoute diagnostics: $($prepareResult.diagnostics | ConvertTo-Json -Compress)" }
            if ($null -eq $prepareResult.result.folder -or ($Check -notin @('CheckGP010Training', 'CheckGP060Intro', 'CheckFD080Evening', 'CheckFD080Morning', 'CheckFD090Travel', 'CheckFD100Notice', 'CheckFD100NoticeEnglish', 'CheckFD120Start', 'CheckFD200Starter', 'CheckFD200Alternate', 'CheckFD210Starter', 'CheckFD240', 'CheckFD240Recovery', 'CheckSO180', 'CheckFD140Workbench', 'CheckFD140WorkbenchEnglish', 'CheckFD150Water', 'CheckGP070Survival', 'CheckGP080Health', 'CheckGP090Shop', 'CheckGP100Debt', 'CheckGP100DebtCalls', 'CheckGP100DebtEnglish') -and
                -not (Test-Path -LiteralPath (Join-Path $prepareResult.result.folder 'slot.json')))) {
                throw "PrepareRoute did not create its isolated slot: $prepare"
            }
        }

        try {
            Start-RunnerPlayMode
            $entry = if ($phase -eq 'route') { 'RunRoute' } else { 'RunResume' }
            if ($Check -eq 'CheckSO180' -and $phase -eq 'route') {
                $opening = Invoke-Entry -Entry 'StartOpening' -Timeout $RunTimeoutSeconds | ConvertFrom-Json
                if ($opening.diagnostics.Count -gt 0 -or $opening.result.passed -lt 1) { throw 'New game opening failed.' }
            }
            $resultText = Invoke-Entry -Entry $entry -Timeout $RunTimeoutSeconds
            $result = $resultText | ConvertFrom-Json
            if ($result.diagnostics.Count -gt 0) { throw "$entry diagnostics: $($result.diagnostics | ConvertTo-Json -Compress)" }
            if ($null -eq $result.result -or $result.result.phase -ne $phase -or $result.result.passed -le 0) {
                throw "$entry returned no successful phase result: $resultText"
            }
            $resultPath = Join-Path $outputDirectory "$Check-$phase.json"
            if ($Check -in 'CheckFD240','CheckFD240Recovery','CheckSO180' -and -not (Test-Path -LiteralPath (Join-Path $prepareResult.result.folder 'slot.json'))) {
                throw 'The first-days route did not create its new slot.'
            }
            if ($Check -eq 'CheckSO090' -or $Check -eq 'CheckSO130' -or ($Check -eq 'CheckSO130English' -and $phase -eq 'route')) {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/pawnshop-$phase.png") | Out-Null
            }
            if ($Check.StartsWith('CheckSO050')) {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/kiosk-$phase.png") | Out-Null
            }
            if ($Check.StartsWith('CheckLY060')) {
                $view = if ($phase -eq 'route') { 'counter' } else { 'presentation' }
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/$view.png") | Out-Null
                if ($Check -eq 'CheckLY060' -and $phase -eq 'resume') {
                    Invoke-Entry -Entry 'FrameWalk' | Out-Null
                    Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/walk.png") | Out-Null
                }
            }
            if ($Check -eq 'CheckGP010Training') {
                if (-not (Test-Path -LiteralPath (Join-Path $prepareResult.result.folder 'slot.json'))) {
                    throw 'The new game did not create the training slot.'
                }
                $view = if ($phase -eq 'route') { 'approach' } else { 'inside' }
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/$view.png") | Out-Null
            }
            if ($Check -eq 'CheckSO080' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/pawnshop.png") | Out-Null
                Invoke-Entry -Entry 'FrameShowcase' | Out-Null
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/showcase.png") | Out-Null
            }
            if ($Check -eq 'CheckSO110' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/appraiser.png") | Out-Null
                Invoke-Entry -Entry 'FrameCompare' | Out-Null
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/compare.png") | Out-Null
            }
            if ($Check -in 'CheckSO100','CheckSO100English' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/repair-shop.png") | Out-Null
                if ($Check -eq 'CheckSO100') {
                    Invoke-Entry -Entry 'FrameWork' | Out-Null
                    Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/terminals.png") | Out-Null
                }
            }
            if (($Check.StartsWith('CheckSO030') -or $Check -eq 'CheckSO040Win') -and $phase -eq 'resume') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/ticket-inspection.png") | Out-Null
            }
            if (($Check.StartsWith('CheckShaped') -or $Check.StartsWith('CheckFD050')) -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/shaped-grid.png") | Out-Null
            }
            if ($Check -eq 'CheckGP050Cart' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/cart.png") | Out-Null
            }
            if ($Check -eq 'CheckGP070Yards' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/needs-hud.png") | Out-Null
            }
            if ($Check -eq 'CheckGP070Survival' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/supply-overflow.png") | Out-Null
            }
            if ($Check -eq 'CheckGP060Intro' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/starter-yard.png") | Out-Null
            }
            if ($Check -eq 'CheckGP080Health' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/health-pause.png") | Out-Null
            }
            if ($Check -eq 'CheckGP120AppliancesEnglish') {
                $view = if ($phase -eq 'route') { 'kitchen' } else { 'desk' }
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/$view.png") | Out-Null
            }
            if ($Check -eq 'CheckGP090Shop' -and $phase -eq 'resume') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/shop.png") | Out-Null
            }
            if ($Check -eq 'CheckFD130Kiosk' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/kiosk.png") | Out-Null
            }
            if ($Check -eq 'CheckFD160Grime') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/grime-$phase.png") | Out-Null
                if ($phase -eq 'resume') {
                    $measurement = Invoke-Entry -Entry 'Measure' -Timeout 45
                    $measured = $measurement | ConvertFrom-Json
                    if ($measured.diagnostics.Count -gt 0 -or $measured.result.pile.overlays -le $measured.result.near.overlays -or
                        $measured.result.near.withGrime.drawCalls -le $measured.result.near.without.drawCalls -or
                        $measured.result.pile.withGrime.drawCalls -le $measured.result.pile.without.drawCalls) {
                        throw "FD-160 render measurement did not confirm both comparison views: $measurement"
                    }
                    [IO.File]::WriteAllText((Join-Path $outputDirectory 'grime-measurement.json'), $measurement, [Text.UTF8Encoding]::new($false))
                    foreach ($model in @('Radio', 'Kettle')) {
                        Invoke-Entry -Entry "Preview$model" | Out-Null
                        Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/grime-$model.png") | Out-Null
                    }
                }
            }
            if ($Check -in 'CheckItemTest','CheckItemTestWash' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/item-test.png") | Out-Null
            }
            if ($Check -eq 'CheckITM420') {
                $view = if ($phase -eq 'route') { 'open' } else { 'closed' }
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/fuse-box-$view.png") | Out-Null
            }
            if ($Check -eq 'CheckITM410' -and $phase -eq 'route') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/shoe-box-open.png") | Out-Null
            }
            if ($Check -eq 'CheckITM430') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/workshop-camera.png") | Out-Null
            }
            if ($Check -eq 'CheckGP030Residential' -and $phase -eq 'resume') {
                Invoke-Pipeline @('capture','game_view','--','--source','camera','--output-path',"$outputDirectory/residential-yard.png") | Out-Null
            }
            [IO.File]::WriteAllText($resultPath, ($result | ConvertTo-Json -Depth 50), (New-Object System.Text.UTF8Encoding($false)))
            [pscustomobject]@{ check = $Check; phase = $phase; passed = $result.result.passed; frames = $result.result.frames; folder = $result.result.folder; result = $resultPath }
        }
        finally { Stop-RunnerPlayMode }
    }
}
finally {
    try {
        Stop-RunnerPlayMode
    }
    catch { $cleanupErrors += "Could not confirm Play Mode stopped: $_" }
    if ($preparedByRunner) {
        try { Invoke-Entry -Entry 'Restore' | Out-Null }
        catch { $cleanupErrors += "Check restore failed: $_" }
    }

    if ($null -ne $originalBackground) {
        try { Invoke-Pipeline @('editor.playmode', 'set_run_in_background', '--', '--enabled', $originalBackground.ToString().ToLowerInvariant()) | Out-Null }
        catch { $cleanupErrors += "Could not restore runInBackground: $_" }
    }
    if ($null -ne $scriptOriginalAutoTick) {
        try { Invoke-Pipeline @('editor', 'set_auto_tick', '--', '--enabled', $scriptOriginalAutoTick.ToString().ToLowerInvariant(), '--interval-ms', "$scriptOriginalAutoTickInterval", '--persist', 'false') | Out-Null }
        catch { $cleanupErrors += "Could not restore auto-tick: $_" }
    }

    try {
        $consoleText = Invoke-Pipeline @('console', 'status')
        Write-Output $consoleText
        $console = $consoleText | ConvertFrom-Json
        if ($console.groundTruth.compilationFailed) {
            $cleanupErrors += 'Unity compilation failed.'
        }
        if ($null -ne $consoleAtStart) {
            $errors = Invoke-Pipeline @('console', 'get', '--', '--level', 'error',
                '--since', "$($consoleAtStart.cursor)", '--since-session', "$($consoleAtStart.session)") | ConvertFrom-Json
            if ($errors.reset -or $errors.dropped) {
                $cleanupErrors += 'Unity console history changed during the route. Check commands.log.'
            }
            elseif ($errors.returned -gt 0) {
                $cleanupErrors += 'Unity logged new errors during the route. Check commands.log.'
            }
        }
    }
    catch { $cleanupErrors += "Could not read Unity console status: $_" }
    try { Invoke-Pipeline @('editor', 'status') | Write-Output }
    catch { $cleanupErrors += "Could not read final Editor status: $_" }
    foreach ($cleanupError in $cleanupErrors) { Write-Warning $cleanupError }
}
if ($cleanupErrors.Count -gt 0) {
    throw ($cleanupErrors -join [Environment]::NewLine)
}
