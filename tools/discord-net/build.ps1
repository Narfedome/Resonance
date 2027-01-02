<#
.SYNOPSIS
    Fabrique les paquets de Discord.Net 3.20.2 corrige (PR 3288 et 3306) dans packages\.

.DESCRIPTION
    Clone l'etiquette 3.20.2 de discord-net/Discord.Net dans un dossier temporaire, applique les deux
    correctifs, puis met en paquet Core, Rest, WebSocket et Dave. Raison et date de fin de vie dans
    README.md.

.EXAMPLE
    .\build.ps1
#>

$ErrorActionPreference = "Stop"

$version = "3.20.2-resonance.1"
$packagesDir = Join-Path $PSScriptRoot "packages"
$cloneDir = Join-Path ([System.IO.Path]::GetTempPath()) "discord-net-$([guid]::NewGuid())"

try {
    git -c advice.detachedHead=false clone --quiet --depth 1 --branch 3.20.2 https://github.com/discord-net/Discord.Net $cloneDir
    if ($LASTEXITCODE -ne 0) { throw "git clone a echoue (code $LASTEXITCODE)." }

    foreach ($patch in "3288.patch", "3306.patch") {
        git -C $cloneDir apply (Join-Path $PSScriptRoot $patch)
        if ($LASTEXITCODE -ne 0) { throw "git apply $patch a echoue (code $LASTEXITCODE)." }
    }

    $projects = "src\Discord.Net.Core", "src\Discord.Net.Rest", "src\Discord.Net.WebSocket", "tools\Discord.Net.Dave"
    foreach ($project in $projects) {
        # ContinuousIntegrationBuild : sans lui, les DLL contiennent le chemin du dossier temporaire,
        # donc le nom du compte Windows. IncludeSymbols=false : pas de .snupkg. NU1510 : Discord.Net
        # traite ses avertissements en erreurs, et le SDK .NET 11 signale une reference superflue.
        dotnet pack (Join-Path $cloneDir $project) -c Release -p:TargetFrameworks=net10.0 -p:Version=$version -p:ContinuousIntegrationBuild=true -p:IncludeSymbols=false -p:WarningsNotAsErrors=NU1510 -o $packagesDir
        if ($LASTEXITCODE -ne 0) { throw "dotnet pack $project a echoue (code $LASTEXITCODE)." }
    }
}
finally {
    if (Test-Path $cloneDir) { Remove-Item $cloneDir -Recurse -Force }
}
