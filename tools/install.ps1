<#
.SYNOPSIS
Installs CodeLab for Visual Studio without questions, for the computers of a classroom.

.DESCRIPTION
Close Visual Studio first. The extension is installed into every Visual Studio 2022 and 2026 on the computer, for the Windows
user who runs the script. A quiet install does not always make Visual Studio read its configuration again, and then the CodeLab
window stays empty, so the script asks for that too.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File install.ps1 -Vsix \\server\share\CodeLab.VS.vsix
#>
param(
    [Parameter(Mandatory = $true)][string] $Vsix,
    # For development: the experimental instance, Exp.
    [string] $RootSuffix = ''
)

$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath $Vsix).ProviderPath
if (Get-Process devenv -ErrorAction SilentlyContinue) {
    throw 'Close Visual Studio first.'
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$studios = @()
if (Test-Path $vswhere) {
    $studios = @(& $vswhere -all -prerelease -version '[17.0,19.0)' -property productPath | Where-Object { $_ -like '*\devenv.exe' })
}
if ($studios.Count -eq 0) {
    throw 'There is no Visual Studio 2022 or 2026 on this computer.'
}

$options = @('/quiet')
if ($RootSuffix) { $options += "/rootSuffix:$RootSuffix" }
# The newest installer knows every Visual Studio on the computer.
$installer = Join-Path (Split-Path ($studios | Sort-Object { (Get-Item $_).VersionInfo.FileMajorPart } | Select-Object -Last 1)) 'VSIXInstaller.exe'
$run = Start-Process $installer -ArgumentList ($options + "`"$path`"") -Wait -PassThru
# 1001: this version is already there.
if ($run.ExitCode -notin 0, 1001) {
    throw "VSIXInstaller ended with $($run.ExitCode). Its log is dd_VSIXInstaller_*.log in $env:TEMP."
}

foreach ($studio in $studios) {
    $options = @()
    if ($RootSuffix) { $options += '/rootSuffix', $RootSuffix }
    $run = Start-Process ([IO.Path]::ChangeExtension($studio, '.com')) -ArgumentList ($options + '/updateConfiguration') -Wait -PassThru -WindowStyle Hidden
    if ($run.ExitCode -ne 0) {
        throw "$studio /updateConfiguration ended with $($run.ExitCode)."
    }
    Write-Output "Installed: $studio"
}
