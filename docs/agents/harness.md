# Harnais de test

Le contrat de vérification de ce projet. Le script `check-contract.sh` du plugin Izanagi, que lance `/izanagi:init`, compare ce fichier à `scripts/check.sh`, à la CI et à `scripts/dev.sh`.

- **Type** : mobile.
- **Systèmes cibles** : linux,windows.
- **Test manuel** : `dotnet build Resonance/Resonance.csproj -f net10.0-android -t:Run`.
- **Déploiement** : à préciser.

## Composants

| Nom | Chemin | Pile | Lancement |
| --- | --- | --- | --- |
| csharp | `.` | csharp |  |

- composant : csharp | . | csharp |

## Couches de test

`scripts/check.sh` lance les couches unitaire et intégration de chaque composant. `scripts/check.sh --complet` lance en plus les couches fonctionnelles, puis l'entrée fonctionnelle du projet.

| Composant | Couche | Dossier | Commande |
| --- | --- | --- | --- |
| csharp | unitaire | `Resonance.Tests` | `dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --no-build` |
| csharp | intégration | sans objet | sans objet |
| csharp | fonctionnelle | sans objet | sans objet |

- couche : csharp | unitaire | Resonance.Tests | dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --no-build
