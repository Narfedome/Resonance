# Clic droit > Executer avec PowerShell.
# Envoie sur Google Play l'AAB deja construit le plus recent de Deploy\PlayStore\, avec les images de
# StoreListing\output\. Ne reconstruit rien et ne touche ni a Windows, ni a la GitHub Release, ni au site.
# Sert a reprendre un envoi refuse par Google Play. -Essai fait controler l'envoi sans rien publier.
# La fenetre reste ouverte a la fin pour lire le resultat.
param([switch]$Essai, [switch]$NoPause)

$ErrorActionPreference = "Stop"
$exitCode = 0
try {
    $repoRoot = Split-Path $PSScriptRoot -Parent
    $localConfig = Join-Path $PSScriptRoot "Build-Release.local.ps1"
    if (Test-Path $localConfig) { . $localConfig }

    $aab = Get-ChildItem (Join-Path $PSScriptRoot "PlayStore") -Filter "Resonance-*.aab" -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -match '^Resonance-\d+\.\d+\.\d+$' } |
        Sort-Object { [version]($_.BaseName -replace '^Resonance-') } | Select-Object -Last 1
    if (-not $aab) { throw "aucun AAB dans Deploy\PlayStore\ : lance d'abord Release-AndroidSeul.ps1." }
    $version = $aab.BaseName -replace '^Resonance-'

    # Meme recherche de cle que Build-Release.ps1.
    $playKey = $env:DMTOOLS_PLAY_SERVICE_ACCOUNT_JSON
    if (-not $playKey) {
        $playKey = Get-ChildItem $PSScriptRoot -Filter *.json |
            Where-Object { try { (Get-Content $_.FullName -Raw | ConvertFrom-Json).type -eq "service_account" } catch { $false } } |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $playKey -or -not (Test-Path $playKey)) { throw "cle Google Play (.json) introuvable dans Deploy\." }

    $playArgs = @(
        "--key", $playKey
        "--package", "com.narfedome.resonance"
        "--aab", $aab.FullName
        "--track", $(if ($env:DMTOOLS_PLAY_TRACK) { $env:DMTOOLS_PLAY_TRACK } else { "production" })
        "--name", $version
        "--listing-images", (Join-Path $PSScriptRoot "StoreListing\output")
        "--changelog", (Join-Path $repoRoot "Website")
        "--changelog-version", ($version -replace '\.\d+$')
    )
    # mapping.txt n'est pas range par version : celui d'une autre construction rendrait les plantages
    # illisibles. Il est ecrit juste avant l'AAB de la meme construction.
    $mapping = Get-Item (Join-Path $repoRoot "Resonance\bin\Release\net10.0-android\mapping.txt") -ErrorAction SilentlyContinue
    if ($mapping -and [math]::Abs(($aab.LastWriteTime - $mapping.LastWriteTime).TotalMinutes) -lt 15) {
        $playArgs += "--mapping", $mapping.FullName
    } else {
        Write-Warning "mapping.txt absent ou d'une autre construction : envoi sans lui."
    }
    if ($Essai) { $playArgs += "--dry-run" }

    Write-Host "=== Google Play : envoi de Resonance $version et des images ===" -ForegroundColor Cyan
    dotnet run (Join-Path $PSScriptRoot "PlayPublisher.cs") -- @playArgs
    if ($LASTEXITCODE -ne 0) { throw "Google Play a refuse l'envoi (code $LASTEXITCODE), rien n'est publie." }
}
catch {
    Write-Host "`nECHEC : $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1
}
if (-not $NoPause) { Read-Host "`nTermine. Appuie sur Entree pour fermer" }
exit $exitCode
