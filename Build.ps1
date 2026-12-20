param(
    [string]$Editor,
    [switch]$DesktopShortcut
)
$ErrorActionPreference = 'Stop'
if (!$Editor) {
    $Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.0.85f2\Editor\Unity.exe"
    if (!(Test-Path -LiteralPath $Editor)) {
        $Editor = "$env:LOCALAPPDATA\PodwarUnity\6000.0.85f2\Editor\Unity.exe"
    }
}
if (!(Test-Path -LiteralPath $Editor)) {
    throw "Unity 6000.0.85f2 not found. Pass -Editor with the full path to Unity.exe."
}
$folder = if ($env:PODWAR_LIVE -eq '1') {'BuildLive'} else {'Build'}
$build = Join-Path $PSScriptRoot $folder
$log = Join-Path $PSScriptRoot 'Logs\build.log'
New-Item -ItemType Directory -Force (Split-Path $log),"$build\Music" | Out-Null
$arguments = @('-batchmode','-quit','-projectPath',('"{0}"' -f $PSScriptRoot),'-executeMethod','WindowsBuild.Build','-logFile',('"{0}"' -f $log))
$job = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
$player = Join-Path $build 'Podwar.exe'
if ($job.ExitCode -ne 0 -or !(Test-Path -LiteralPath $player)) {
    throw "Unity failed with exit code $($job.ExitCode). Check $log."
}
if ($DesktopShortcut) {
    $shell = New-Object -ComObject WScript.Shell
    $path = Join-Path ([Environment]::GetFolderPath('Desktop')) 'ПОДШАР.lnk'
    $shortcut = $shell.CreateShortcut($path)
    $shortcut.TargetPath = $player
    $shortcut.WorkingDirectory = $build
    $shortcut.Save()
}
Write-Output $player
