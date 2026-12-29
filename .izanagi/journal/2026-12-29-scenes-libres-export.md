# Journal, plan : docs/plans/2026-12-29-scenes-libres-export.md

## Contrôle avant la tranche 1

- Tâches 1 et 2 (`ImportExportServiceTests.cs`) : la tâche 1 ajoute la délégation de `GetExportableFreeScenesAsync` au décorateur, la tâche 2 ajoute des tests. Pas de conflit.
- Tâches 1 et 2 (`GetExportableFreeScenesAsync`) : la signature produite est celle consommée.
- Tâches 1 et 3 (`CreateFreeSceneAsync`) : l'ordre d'import dépend de la correction de position de la tâche 1. Pas de conflit.
- Tâches 2 et 3 (`FreeScenes`, `FreeSceneExport`) : `FreeSceneExport` hérite de `SceneExport`, donc `sceneLinks` et `ImportSceneTracksAsync` l'acceptent tel quel.
- Tâche 1 : ses tests concordent avec le code demandé ; `Resonance.Core/Data/*` n'est pas touché.
- Tâche 2 : ses tests lisent le manifeste seul, sans dépendre de l'import de la tâche 3.
- Tâche 3 : ses tests concordent avec le code demandé ; le bilan affiché n'a pas de test (couche MAUI).

## Tranche 1

- Tâche 1 : terminée (commits 5990f02..9451ca0, revue nette)
- Tâche 2 : mineur : aucun test ne tombe si on retire le contrôle d'annulation à chaque scène libre de l'export (Jugement)
- Tâche 2 : terminée (commits 038fcf4..6336613, 1 constat noté)
- Tâche 3 : tour de correction 1/3 (1 traité, 0 ouvert : test d'annulation pendant la création des scènes libres, commits d8fe1eb..3c119ce)
- Tâche 3 : terminée (commits e88dba6..3c119ce, revue nette)
- Revue tranche 1, tour 1 (niveau eleve) : Standards 1 Important (annexe, ligne IOX-02, corrigé en 44d0b15), Spec 1 Jugement, Sécurité rien.
- Revue tranche 1 : écarté : test dédié au contrôle d'annulation par scène libre à l'export. Raison : sans ce contrôle l'export annulé lève quand même l'exception, un peu plus tard ; la tâche 4 étend `Export_StopsWhenCancelled` au niveau « Scènes libres ».
- Revue tranche 1, tour 2 : aucun constat (Standards, Spec, Sécurité). Revue convergée en 2 tours, niveau eleve.
Tranche 1 : fusionnée, 2 tours de revue, niveau eleve

## Contrôle avant la tranche 2

- Tâches 4 et 5 (`ExportLevel.FreeScenes`, `ExportRequest.FreeSceneId`) : les noms et types produits sont ceux consommés. Pas de fichier commun.
- Tâche 4 : ses tests concordent avec le code demandé ; `ExportAsync` lève avant d'ouvrir le zip, donc rien n'est écrit dans le flux.
- Tâche 5 : aucun test (couche MAUI) ; la compilation de l'écran se vérifie par la CI et l'essai sur l'émulateur.

## Tranche 2

- Tâche 4 : mineur : `Export_OneFreeScene_ContainsOnlyItAndItsTracks` ne contrôle pas que `Library` est absente du manifeste (Nit)
- Tâche 4 : terminée (commits 1b82980..198a2fd, 1 constat noté)
- Décision : la tâche 5 corrige aussi `TourImportBody`, parce que l'import ajoute désormais des scènes libres et que ce texte ne cite que les campagnes. Si c'est faux : un texte à remettre.
- Tâche 5 : mineur : la bulle de visite `TourExportCampaignTitle` (« Quelle campagne ») garde son titre alors que son corps parle aussi des scènes libres (Jugement)
- Tâche 5 : terminée (commits 797079b..956d044, 1 constat noté)
- Revue tranche 2, tour 1 (niveau normal) : Standards 1 Important (aucun test n'observe les canaux au niveau « Scènes libres », alors que l'annexe l'annonce ; corrigé en dffb239), 1 Nit (`Library`, corrigé en dffb239), 1 Jugement (titre `TourExportCampaignTitle`, posé à l'utilisateur) ; Spec 0 Important, 2 Jugements (le même titre, et l'arrêt sans message ci-dessous).
- Revue tranche 2 : écarté : l'export s'arrête sans message quand la scène choisie n'est plus exportable. Raison : la liste se recharge à chaque arrivée sur l'écran, le cas est donc très rare, et le libellé revenu à « Toutes » montre le changement.
- Classe déjà signalée en tranche 1 : couverture annoncée plus large que ce que les tests observent (IOX-02 deux fois). À traiter à la rétrospective.
- Revue tranche 2, tour 2 : aucun constat (Standards, Spec). Revue convergée en 2 tours, niveau normal.
- Revue tranche 2 : Jugement tranché par l'utilisateur : `TourExportCampaignTitle` devient « Campagne ou scènes libres » / “Campaign or free scenes”.
Tranche 2 : fusionnée, 2 tours de revue, niveau normal

## Revue du jalon

- Tour 1 (niveau eleve) : Standards 1 Important (annexe IOX-02 : absence des scènes libres non observée en structure seule et en bibliothèque seule), 2 Nits (commentaires qui oublient les scènes libres ; « La bibliothèque seule » au lieu du nom du niveau), 2 Jugements ; Spec 1 Préexistant (modifier la scène par défaut sans changer son nom enregistre « Scène libre », donc l'export la prend), 1 Jugement ; Sécurité rien.
- Jugement présenté à l'utilisateur, laissé sauf avis contraire : une scène libre nommée exactement « Freeform » et vide n'est pas exportée. Raison : cas rare, scène vide, critère fixé par le plan.
- Jugement présenté, laissé sauf avis contraire : la bulle « Campagne ou scènes libres » vise la seule ligne « Campagne ». Raison : la visite s'ouvre au niveau par défaut, où cette ligne est visible.
- Jugement présenté, laissé sauf avis contraire : assertions répétées dans deux tests sur « Taverne ».
- Tour 1, corrections : Important et Nits corrigés (commits 8140921, fd8d23a) ; IOX-02 est couverte entièrement.
- Tour 2 : Standards 1 Nit (nom de test trop étroit, corrigé en 18dc1c1) et 1 Préexistant d'une ligne (renvoi de commentaire, corrigé en 18dc1c1) ; Spec 1 Nit ; Sécurité rien. Revue convergée en 2 tours, niveau eleve.
- Écarté : le plan cite encore l'ancien nom du test (Nit Spec). Raison : le plan décrit ce qui était prévu, l'annexe est à jour.
- En attente de l'utilisateur : corriger dans ce jalon le faux renommage de la scène par défaut, ou ouvrir une issue.

## Correctif nom-scene-par-defaut

- Demandé par l'utilisateur (« Oui, corrige »).
- Geste : modifier la scène libre par défaut, vide et jamais renommée, en changeant seulement son icône ; elle était ensuite exportée.
- Cause : `EditFreeSceneAsync` enregistre comme titre le nom traduit affiché dans le dialogue, à la place de `Freeform` ; le filtre d'export croit la scène renommée. Test rouge : commit 2af179f.
- Limite : une scène déjà enregistrée sous « Scène libre » le reste, rien ne la distingue d'un renommage voulu.
- Revue du correctif : tour 1, Standards rien, Spec rien. Convergée en 1 tour. 290 tests passent.
- Essai du correctif et du jalon entier sur l'émulateur (1.3.462) : icône seule changée, titre resté `Freeform` et scène absente de la liste d'export ; scène renommée proposée ; sauvegarde complète restaurée à l'identique dans une appli vide (5 campagnes, 4 scènes libres) ; bulle « Campaign or free scenes » vue en anglais.
- Correctif nom-scene-par-defaut : le dialogue enregistrait le nom traduit de la scène par défaut comme titre.
Correctif nom-scene-par-defaut : niveau normal
