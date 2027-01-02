# Discord.Net corrigé

La diffusion vers un salon vocal Discord passe par Discord.Net 3.20.2, auquel il manque deux corrections du chiffrement vocal (DAVE) :

- [PR 3288](https://github.com/discord-net/Discord.Net/pull/3288) (`3288.patch`), fusionnée après la 3.20.2 : les membres du salon ne sont pas reconnus.
- [PR 3306](https://github.com/discord-net/Discord.Net/pull/3306) (`3306.patch`), encore ouverte le 2027-01-02 : les numéros de transition sont lus à l'envers.

`packages/` contient les quatre paquets corrigés, en version `3.20.2-resonance.1`. Le `nuget.config` de la racine y prend tous les paquets `Discord.Net.*`.

## Refaire les paquets

`tools/discord-net/build.ps1`, avec git et le SDK .NET 10 ou plus récent.

Le script s'arrête si l'étiquette `3.20.2` ne pointe plus sur le commit `be2c8de62d27e38c4e886c209eb1fd9fe4fca1f4`, le sien sur GitHub le 2027-01-02 et celui de la copie lue pendant l'essai.

NuGet garde en cache une version déjà restaurée. Si le contenu des paquets change, augmente le numéro (`-resonance.2`) dans `build.ps1` et dans `Resonance/Resonance.csproj`, et supprime les anciens `.nupkg`.

## Quand supprimer ce dossier

Dès qu'une version publiée de Discord.Net contient les PR 3288 et 3306 :

1. mets cette version de `Discord.Net.WebSocket` dans `Resonance/Resonance.csproj` ;
2. supprime `tools/discord-net/`, la source `discord-net-local` et son motif dans `nuget.config`, et l'exception de `.gitignore` ;
3. mets à jour l'entrée Discord.Net de `THIRD-PARTY-NOTICES.txt`.
