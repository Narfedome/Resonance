# Resonance : spécification de l'existant

## But

Décrire Resonance tel qu'il est au 2026-12-04, comportement visible par comportement visible, écran par écran. Aucune fonctionnalité nouvelle.

Pourquoi : qu'un jalon futur sache ce qu'il ne doit pas casser. Chaque règle porte un identifiant stable (`MIX-12`) qu'un jalon cite quand il la modifie, et qu'une revue vérifie quand il ne doit pas la toucher.

La couverture de chaque règle par les tests est tenue dans `docs/specs/2026-12-02-resonance-couverture.md`.

## Buts, hors périmètre, échec

**Buts**

- Chaque comportement visible de l'appli figure dans une règle courte, vérifiable à la main.
- Les règles sont rangées par écran, avec un identifiant stable.
- Les imperfections connues et acceptées sont listées à part, pour qu'on ne les prenne pas pour des oublis de la spec.

**Hors périmètre**

- Toute fonctionnalité nouvelle et tout correctif de comportement : le code de ce jalon ne fait que figer l'existant.
- Les détails d'implémentation (classes, requêtes, threads), sauf quand ils ont un effet visible.
- La correction des écarts connus (`ECA`).
- Les tests de la couche fonctionnelle (Appium) : la couche reste « sans objet » dans ce jalon.
- Les règles d'affichage pur (onglets, états vides, visites, raccourcis) : seule la spec les protège.

**Ce serait un échec si**

- un comportement visible important manquait, de sorte qu'un jalon le casse sans qu'aucune règle ne le signale ;
- une règle décrivait un comportement que l'appli n'a pas ;
- un identifiant changeait de sens d'une version de la spec à l'autre.

## Contraintes

- Appli .NET 10 MAUI : Android, Windows, iOS. Tout est local (SQLite et fichiers dans le dossier de l'appli), sans compte ni serveur. Seule la diffusion Discord, facultative, passe par le compte et le bot Discord de l'utilisateur (D12).
- Les identifiants sont définitifs. Une règle retirée garde son numéro, marqué « retirée » ; une règle nouvelle prend le numéro suivant de sa section.
- Un jalon qui change un comportement met à jour la règle concernée dans la même PR.

## Approches considérées

- **A. Écran par écran, règles numérotées** — retenue. Correspond à la demande (« écran par écran, en détail ») et donne à chaque règle un nom citable. Coût : un document long, à tenir à jour.
- **B. Par règle métier** (import, dédoublonnage, cascade…). Plus court, plus stable quand l'interface change, mais laisse sans place les règles d'affichage (onglets, états vides, raccourcis).
- **C. A plus des tests de caractérisation.** Meilleure garantie, mais c'est un chantier de code, surtout pour la couche MAUI que les tests ne voient pas. Retenue ensuite en partie (D6) : couche unitaire seule, sur les règles que Core peut porter.

## Décisions

### Décisions de l'utilisateur

- **D1 (2026-12-04)** Le premier jalon Izanagi est la spec de l'existant seule, sans fonctionnalité nouvelle.
- **D2 (2026-12-04)** La spec sert à ce qu'un jalon futur sache ce qu'il ne doit pas casser : elle décrit les comportements visibles et les règles écran par écran, en détail.
- **D3 (2026-12-04)** Les six parties (mixeur, campagnes, bibliothèque, import/export, réglages et accueil, « Nous écrire » et transverses) sont validées telles que redites pendant le cadrage.
- **D4 (2026-12-04)** Forme retenue : approche A, écran par écran avec règles numérotées.
- **D5 (2026-12-04)** Le vocabulaire du domaine est celui de `CONTEXT.md` : chapitre (pas session), canal, piste, ambiance et effet, scène libre et favorite, catégorie, pack, empreinte et doublon, arrêter / éteindre / couper, volume général et volume du canal, accueil et visite guidée, démarrage auto. La spec et les jalons suivants l'emploient.
- **D6 (2026-12-04)** Le jalon comprend aussi des tests de caractérisation qui figent des règles, sans changer de comportement : couche unitaire seule (`Resonance.Tests`) ; les décisions de navigation du mixeur et de formulaire des Campagnes sont extraites en fonctions pures dans `Resonance.Core` pour être testables ; une annexe relie chaque règle à ses tests.
- **D7 (2026-12-29)** Jalon « export des scènes libres » : les scènes libres entrent dans la sauvegarde complète, et un cinquième niveau d'export, « Scènes libres », en exporte une seule ou toutes, toujours avec leurs canaux et leur audio. Raison : l'écart ECA-01 faisait perdre les scènes libres à qui changeait d'appareil, et une scène libre se partage facilement puisqu'elle sert dans n'importe quelle partie. Écartés pour ce jalon : une liste à cocher, l'export depuis « Mes scènes libres », une variante sans audio (il n'en resterait qu'un nom et une icône).
- **D8 (2026-12-29)** Une scène libre importée est toujours créée à neuf, comme une campagne (IOX-08), même si elle existe déjà ; elle garde son icône et son statut de favorite. Écarté : ignorer une scène identique, car deux scènes de même nom peuvent avoir des réglages différents.
- **D9 (2026-12-29)** La scène libre par défaut n'est pas exportée tant qu'elle est vide et jamais renommée : sinon chaque restauration en ajouterait une de plus.
- **D10 (2026-12-29)** Le format des packs garde sa version. Une ancienne version de l'appli importe donc une nouvelle sauvegarde complète sans ses scènes libres et sans prévenir, mais refuse un pack du niveau « Scènes libres ». Raison : refuser toute la sauvegarde priverait aussi des campagnes et de la bibliothèque. Écarté : une nouvelle version de format, refusée en bloc par les anciennes applis.
- **D11 (2026-12-29)** Le bilan d'import compte les scènes libres importées, seulement s'il y en a.
- **D12 (2027-01-02)** Jalon « diffusion Discord » : Resonance diffuse son propre son dans un salon vocal Discord, sur Windows d'abord. La fonction est publique, et chacun crée son propre bot, avec un guide dans l'appli. Raison : le code secret d'un bot commun, livré dans l'appli, pourrait en être extrait, et un relais commun demanderait un serveur. Écarté : une fonction cachée, réservée à l'auteur.
- **D13 (2027-01-02)** La diffusion se lance et s'arrête par un bouton du mixeur, l'écran ouvert pendant la partie. Écarté : la placer dans les réglages.
- **D14 (2027-01-02)** Le dernier salon est retenu, parce qu'une table joue presque toujours dans le même. Écarté : le demander à chaque fois.
- **D15 (2027-01-02)** Pendant l'écoute d'une piste de la bibliothèque, Discord reçoit un silence, pour ne rien dévoiler aux joueurs. Raison : le bot reçoit tout le son de l'appli, sans pouvoir en séparer l'écoute. Écartés : laisser passer l'écoute ; envoyer la scène sans l'écoute, qui demanderait de refaire la lecture du mixeur.
- **D16 (2027-01-02)** Une coupure de Discord ne touche jamais le son de l'appareil. L'appli réessaie seule pendant une minute, puis arrête la diffusion et prévient.
- **D17 (2027-01-02)** Le code secret du bot reste sur l'appareil, protégé, hors des packs et du journal d'erreurs. Le bot ne demande que les droits de voir les salons, de s'y connecter et de parler, et il n'écoute pas les joueurs.

### Choix de Claude

- **C1 (2026-12-04)** Préfixes d'identifiants : `MIX`, `CAM`, `BIB`, `IOX`, `ACC` (accueil et visites), `REG` (réglages), `ECR` (« Nous écrire »), `TRV` (transverses), `ECA` (écarts connus). Raison : un préfixe par section, lisible dans un titre de PR.
- **C2 (2026-12-04)** Les imperfections connues vont dans « Écarts connus » et non dans les règles : elles décrivent l'état actuel, mais un jalon peut les corriger sans qu'on parle de régression.
- **C3 (2026-12-04)** Les durées et seuils chiffrés (500 ms, 250 ms, 300 ms, 15 pistes par page, plafonds d'import) sont écrits dans les règles : un changement de valeur doit être un choix conscient.
- **C4 (2026-12-04)** Le mot « chapitre » est celui de l'interface ; le code dit `Session`. La spec emploie « chapitre » (confirmé par D5).
- **C5 (2027-01-02)** Préfixe `DIS` pour la diffusion Discord, qui a ses propres règles sur deux écrans (mixeur et réglages).

## Règles

### Mixeur (`MIX`)

**Chargement et navigation**

- **MIX-01** Le mixeur affiche une seule scène à la fois.
- **MIX-02** Ouvert sans scène chargée, il ouvre la dernière scène libre utilisée (préférence `Mixer.LastFreeSceneId`), ou à défaut la première scène libre.
- **MIX-03** Le sélecteur de scène va de la campagne au chapitre puis à la scène. Il refuse, avec un message, une campagne sans chapitre et un chapitre sans scène.
- **MIX-04** Le choix dans le sélecteur se fait par position dans la liste, pas par titre : deux chapitres de même nom restent sélectionnables.
- **MIX-05** Les flèches précédent/suivant passent à la scène voisine ; en bout de chapitre, au chapitre voisin seulement s'il existe et a des scènes, jamais plus loin. Sinon la flèche est masquée.
- **MIX-06** Pendant le chargement d'une scène, la navigation est bloquée.

**Changement de scène**

- **MIX-07** Au changement de scène, les réglages de la scène quittée sont enregistrés, puis ses canaux s'éteignent en fondu en arrière-plan pendant que ceux de la nouvelle démarrent (fondu croisé).
- **MIX-08** Une piste dont le fichier manque est ignorée sans message.
- **MIX-09** Les échecs de chargement d'une scène sont regroupés en un seul message.
- **MIX-10** Les canaux en démarrage auto se lancent à l'ouverture de la scène.

**Canaux**

- **MIX-11** Deux familles de canaux : les ambiances (onglet « Ambiances et musique ») bouclent et s'affichent en tranches ; les effets jouent une fois et s'affichent en pads. Le réglage « effet ponctuel » d'un canal décide de sa famille.
- **MIX-12** Sur téléphone, un onglet par famille ; un point sur l'onglet caché signale qu'un de ses canaux joue. Sur Windows, les deux familles sont côte à côte.
- **MIX-13** Ajouter un canal ouvre le sélecteur de la bibliothèque ; si on annule, le canal n'est pas créé.
- **MIX-14** Le glisser-déposer range les canaux à l'intérieur d'une famille, jamais d'une famille à l'autre.
- **MIX-15** Un seul panneau d'actions en bas d'écran permet d'arrêter, changer le son, régler ou retirer un canal.
- **MIX-16** Retirer un canal demande confirmation. Si on annule, la lecture reprend seulement si elle était en cours.
- **MIX-17** Les réglages d'un canal se changent dans une boîte de dialogue : volume, boucle, fondu d'entrée, fondu de sortie, démarrage auto, effet ponctuel.
- **MIX-18** Le volume et la boucle d'un canal sont enregistrés 500 ms après le dernier changement.
- **MIX-19** Le démarrage auto n'est jamais écrasé par l'état de lecture du canal.
- **MIX-20** Couper un canal pendant un fondu est pris en compte par les paliers suivants du fondu.
- **MIX-21** La barre de progression des canaux se rafraîchit toutes les 250 ms tant que le mixeur est affiché.

**Commandes globales**

- **MIX-22** « Tout lancer » lance les ambiances seulement.
- **MIX-23** « Tout arrêter » coupe tous les canaux, y compris ceux qui finissent leur fondu de sortie.
- **MIX-24** Le volume général est retenu d'un lancement à l'autre (préférence `mixer_master_volume`).
- **MIX-25** Raccourcis Windows, avec Ctrl : ← et → changent de scène ; Entrée lance tout ; Espace éteint tout en fondu ; Retour arrière arrête tout ; ↑ et ↓ règlent le volume général par pas de 0,1.

**Scènes libres**

- **MIX-26** Une scène libre n'appartient à aucun chapitre ; elle a une icône et peut être favorite.
- **MIX-27** Le menu du feu de camp propose, dans cet ordre : revenir à la scène de campagne quittée, les scènes favorites, nouvelle scène, toutes les scènes.
- **MIX-28** Dans la liste complète, un appui long permet de modifier ou de supprimer une scène libre ; la liste se rouvre après la modification ou la suppression.
- **MIX-29** Supprimer la scène libre affichée fait basculer le mixeur sur une autre scène libre.
- **MIX-30** Une étoile dans l'en-tête met la scène libre en favori ou l'en retire.

**Effets d'autres écrans**

- **MIX-31** Supprimer une piste de la bibliothèque retire les canaux qui la jouent.
- **MIX-32** Supprimer dans les Campagnes la scène affichée, son chapitre ou sa campagne vide le mixeur et remet son sélecteur à zéro.
- **MIX-33** Toucher le nombre au-dessus du volume d'un canal coupe son son sans arrêter la lecture ; un second appui le rétablit.

### Campagnes (`CAM`)

**Affichage**

- **CAM-01** Une seule page montre campagnes, chapitres et scènes en accordéon.
- **CAM-02** Une seule branche dépliée par niveau : déplier une campagne replie la campagne dépliée, de même pour les chapitres.
- **CAM-03** Taper le corps d'une ligne la déplie et la sélectionne, sans jamais la replier ; seul le chevron replie.
- **CAM-04** Sans aucune campagne, un état vide propose « Créer ». Il ne s'affiche jamais avant la fin du premier chargement.

**Créer, modifier, supprimer**

- **CAM-05** Un seul bouton « + » ouvre un formulaire générique (type, parent, nom). Le type et le parent sont pré-remplis d'après la ligne sélectionnée et restent modifiables : rien de sélectionné → campagne ; campagne → chapitre ; chapitre ou scène → scène.
- **CAM-06** Le nom est nettoyé des espaces et prend une majuscule initiale ; un nom vide est refusé.
- **CAM-07** Un nouvel élément se place en dernier parmi ses frères.
- **CAM-08** Modifier ouvre le même formulaire, type verrouillé. Changer le parent déplace un chapitre vers une autre campagne ou une scène vers un autre chapitre ; l'élément se range en dernier chez son nouveau parent.
- **CAM-09** Supprimer demande confirmation et emporte tout ce qui est dessous (chapitres, scènes, pistes de scène).

**Réordonner et lancer**

- **CAM-10** Le glisser-déposer ne réordonne qu'entre frères de même niveau et de même parent ; toute autre combinaison est ignorée sans message.
- **CAM-11** Une ligne dépliée se replie quand on commence à la glisser : on ne déplace jamais un sous-arbre déplié.
- **CAM-12** « Lancer » sur une scène ouvre le mixeur puis y charge la scène.

**Effets de bord**

- **CAM-13** Une campagne importée apparaît dans la liste sans redémarrer l'appli.
- **CAM-14** À l'ouverture de la page, une fois par lancement de l'appli, les messages « Nous écrire » en attente repartent en arrière-plan (voir ECR-09).

### Bibliothèque (`BIB`)

**Deux usages**

- **BIB-01** La même liste sert à l'onglet Bibliothèque (gestion) et au sélecteur de piste du mixeur (choix, avec Valider et Annuler).
- **BIB-02** Dans le sélecteur, on ne peut ni importer, ni ajouter, ni modifier, ni supprimer, ni gérer les catégories ; la carte de bibliothèque vide n'y propose pas l'import.
- **BIB-03** Quitter l'écran arrête l'écoute en cours et interrompt le chargement de la liste.

**Affichage**

- **BIB-04** Les pistes sont rangées par catégorie, puis par ordre d'ajout.
- **BIB-05** Elles arrivent par pages de 15 au fil du défilement. Sur Windows, la liste charge d'autres pages d'elle-même si elle ne remplit pas l'écran.
- **BIB-06** Avec le filtre « Toutes les catégories », chaque groupe a un en-tête ; avec une catégorie choisie, l'en-tête est masqué.
- **BIB-07** La première piste est sélectionnée d'office, avec un contour doré.
- **BIB-08** La liste se charge une fois par lancement, puis se recharge après un import, une modification de piste, un changement de catégories ou un changement de langue.

**Recherche et filtres**

- **BIB-09** La recherche porte sur le titre, sans tenir compte des majuscules ni des accents, se combine au filtre de catégorie et s'applique 300 ms après la dernière frappe.
- **BIB-10** Le filtre propose « Toutes les catégories », « Aucune catégorie » (pistes sans catégorie) puis les catégories créées.
- **BIB-11** Liste vide : bibliothèque vide → carte avec les raccourcis d'import ; catégorie vide → simple message ; recherche sans résultat → message dédié.

**Import multiple**

- **BIB-12** On choisit les fichiers, puis une catégorie : aucune, existante ou nouvelle. Annuler à ce moment n'importe rien.
- **BIB-13** Titre, durée et pochette viennent des tags ; sans tags lisibles, le titre est le nom du fichier.
- **BIB-14** Un fichier déjà présent (même empreinte) devient une nouvelle piste qui réutilise le fichier et la pochette déjà stockés.
- **BIB-15** Une progression s'affiche pendant l'import ; à la fin, un bilan donne les pistes importées, les doublons et les échecs.

**Ajouter ou modifier une piste**

- **BIB-16** Le formulaire contient le titre, le fichier et la catégorie.
- **BIB-17** Choisir un fichier pré-remplit le titre (sans extension) et la durée.
- **BIB-18** Rien n'est écrit tant qu'on n'a pas enregistré.

**Sélection multiple et suppression**

- **BIB-19** Un appui long coche une piste et fait entrer en mode sélection ; ensuite un simple appui coche ou décoche.
- **BIB-20** « Tout sélectionner » prend aussi les pistes pas encore chargées ; un second appui décoche tout.
- **BIB-21** Changer de filtre ou de recherche vide la sélection. La croix quitte le mode sélection.
- **BIB-22** Le bouton Supprimer supprime la sélection, ou à défaut la piste courante, après confirmation.
- **BIB-23** Les pistes supprimées sont aussi retirées des scènes et du mixeur.
- **BIB-24** Un fichier audio ou une pochette n'est effacé du disque que si aucune autre piste ne s'en sert.

**Catégories**

- **BIB-25** Les catégories ont leur propre écran : créer, renommer, supprimer.
- **BIB-26** « Aucune catégorie » est réservé : il ne se renomme ni ne se supprime, et on ne peut pas créer une catégorie de ce nom.
- **BIB-27** Renommer vers un nom existant fusionne les deux catégories.
- **BIB-28** Supprimer une catégorie garde ses pistes, qui passent dans « Aucune catégorie ».

### Import et export (`IOX`)

**Le format**

- **IOX-01** Un pack `.dmpack` est un zip contenant un manifeste, sa signature et les fichiers audio nommés par leur empreinte.

**Export**

- **IOX-02** Cinq niveaux : structure seule d'une campagne (sans canaux ni audio) ; structure avec canaux d'une campagne (réglages des canaux et audio utilisé) ; scènes libres (une seule ou toutes, avec canaux et audio utilisé) ; bibliothèque seule ; sauvegarde complète (toutes les campagnes avec canaux, toutes les scènes libres avec canaux, toute la bibliothèque y compris les pistes inutilisées, les catégories).
- **IOX-03** Les deux premiers niveaux demandent une campagne ; sans campagne choisie, un message le dit.
- **IOX-04** Le fichier est nommé d'après le niveau, la campagne ou la scène libre choisie le cas échéant, et la date.
- **IOX-05** On choisit l'emplacement, une progression avance piste par piste, et on peut annuler.
- **IOX-06** Une piste dont le fichier a disparu est omise de l'export sans message.
- **IOX-17** La scène libre par défaut n'est jamais exportée tant qu'elle est vide et n'a pas été renommée. Les autres scènes libres le sont, même vides.
- **IOX-18** Au niveau « Scènes libres », on choisit toutes les scènes (par défaut) ou une seule. S'il n'y en a aucune à exporter, un message le dit et aucun fichier n'est créé.

**Import : refus en bloc**

- **IOX-07** Le pack entier est refusé, avec un message, si : une entrée du zip est inattendue ; une entrée dépasse 500 Mo ou le total 20 Go ; la signature manque ou ne correspond pas (manifeste retouché) ; la version de format est inconnue ; le manifeste est incohérent.

**Import : ce qui est créé**

- **IOX-08** L'import ne remplace jamais rien : chaque campagne importée est créée à neuf, même si elle existe déjà.
- **IOX-09** Seules les pistes sont dédoublonnées, par empreinte : une piste déjà présente est réutilisée.
- **IOX-10** Une piste est rejetée individuellement si son empreinte ne correspond pas, si son fichier manque dans le zip ou si ce n'est pas de l'audio. Les canaux qui l'utilisaient sont omis.
- **IOX-11** Les catégories des pistes importées sont créées si elles manquent.
- **IOX-12** Les sorts et leurs catégories des anciens packs sont ignorés.
- **IOX-13** À la fin, un bilan donne les campagnes importées, les scènes libres importées s'il y en a, les pistes copiées, réutilisées et rejetées (avec les causes de rejet s'il y en a) et la durée de chaque étape.
- **IOX-14** Annuler un import garde ce qui est déjà importé, rafraîchit les listes et n'affiche pas de bilan.
- **IOX-19** Chaque scène libre du pack est créée à neuf, même si elle existe déjà, à la suite des scènes libres présentes et dans l'ordre du pack. Elle garde son nom, son icône, son statut de favorite et les réglages de ses canaux.
- **IOX-20** L'import ne change pas la scène ouverte dans le mixeur.
- **IOX-21** Un pack fait avant l'arrivée des scènes libres dans l'export s'importe comme avant. Une version de l'appli antérieure à cette arrivée importe une nouvelle sauvegarde complète sans ses scènes libres et sans prévenir, et refuse un pack du niveau « Scènes libres ».

**Campagne d'exemple**

- **IOX-15** Un pack d'exemple par langue (français, anglais ; anglais par défaut) est embarqué. Il est proposé à la fin de l'accueil et rechargeable depuis les Réglages.
- **IOX-16** S'il a déjà été chargé, une confirmation prévient qu'un nouveau chargement crée une copie.

### Accueil et visites guidées (`ACC`)

- **ACC-01** Tant que l'accueil n'a jamais été terminé (préférence `has_launched`), l'appli s'ouvre sur l'accueil et non sur les onglets.
- **ACC-02** L'accueil a cinq étapes avec Précédent et Suivant : bienvenue et langue ; campagne, chapitre et scène ; bibliothèque et mixeur ; sauvegarde et partage ; palette, puis « Charger la campagne d'exemple » ou « Partir de zéro ».
- **ACC-03** Les deux boutons de fin terminent l'accueil et mènent à l'onglet Campagnes. Si l'exemple ne se charge pas, une erreur s'affiche et l'accueil se termine quand même.
- **ACC-04** Cinq visites guidées, chacune à la première arrivée sur son écran : Campagnes, Bibliothèque, Mixeur, Import/export, Réglages d'un canal (à la première ouverture de la boîte).
- **ACC-05** La visite du mixeur démarre au premier lancement d'une scène de campagne, pas d'une scène libre, une fois les canaux chargés.
- **ACC-06** Une visite saute les étapes dont la cible n'existe pas (pas de scène, pas de piste). Celle du mixeur s'adapte : scène avec ou sans canaux, bibliothèque vide ou non.
- **ACC-07** Pas de visite hors Android, iOS et Windows.

### Réglages (`REG`)

**Apparence**

- **REG-01** Langue : français ou anglais. Le changement s'applique tout de suite, y compris aux libellés déjà affichés.
- **REG-02** Thème : système, clair ou sombre. En mode système, l'appli suit le système en direct.
- **REG-03** Palette : Nuit et or, Forêt profonde, Taverne ambrée, Acier brume ; chacune a son filigrane.
- **REG-04** Langue, thème et palette sont retenus d'un lancement à l'autre.

**Stockage**

- **REG-05** L'écran affiche la place occupée par les pistes, les pochettes et les ressources.
- **REG-06** « Nettoyer » supprime, après confirmation, les fichiers qu'aucune piste n'utilise, puis donne la place libérée. S'il n'y a rien, un message le dit.
- **REG-07** « Tout supprimer » est refusé si quelque chose joue. Sinon il demande deux confirmations, vide le mixeur, efface toutes les pistes et recharge la bibliothèque.

**Le reste**

- **REG-08** Accès à l'import/export.
- **REG-09** Recharger la campagne d'exemple (voir IOX-16).
- **REG-10** Relancer les visites : toutes redeviennent à faire, et celle des Campagnes démarre tout de suite.
- **REG-11** Revoir l'accueil depuis la première étape.
- **REG-12** « Nous écrire », lien de don, version de l'appli sur trois chiffres.
- **REG-13** Partager le journal d'erreurs, visible seulement s'il n'est pas vide. Sur Windows, l'Explorateur s'ouvre sur une copie du fichier.

### « Nous écrire » (`ECR`)

- **ECR-01** Si l'adresse du relais n'est pas configurée, « Nous écrire » ouvre l'ancien formulaire Google ; elle l'est aujourd'hui.
- **ECR-02** Quatre types de message : bug (par défaut), traduction, idée, autre. Le libellé et l'aide du champ « Détails » suivent le type.
- **ECR-03** Le champ « Où ? » n'apparaît que pour une traduction.
- **ECR-04** « Envoyer » n'est actif qu'avec un résumé et des détails non vides, dans les limites : 120 caractères pour le résumé, 5 000 pour les détails, 200 pour « Où ? ».
- **ECR-05** Jusqu'à 3 captures d'écran, réduites à 1 600 px ; une image encore trop lourde est écartée sans message.
- **ECR-06** Les infos techniques sont jointes par défaut et peuvent être décochées. « Voir ce qui est envoyé » les montre : version et build, plateforme, système, appareil, langue, et les 40 dernières lignes du journal d'erreurs.
- **ECR-07** Aucun compte : le message part vers le relais commun. Envoyé → message de confirmation.
- **ECR-08** Échec passager (réseau, relais indisponible, trop d'envois) → le message est gardé sur l'appareil et l'utilisateur est prévenu qu'il attend. Refus définitif → le formulaire reste ouvert avec son texte.
- **ECR-09** Les messages en attente repartent au lancement suivant (voir CAM-14), du plus ancien au plus récent ; le renvoi s'arrête au premier échec passager ; un fichier illisible est retiré de la file ; le renvoi ne bloque jamais le démarrage.

### Diffusion Discord (`DIS`)

Règles décidées le 2027-01-02 (D12 à D17), à livrer par le jalon « diffusion Discord » ; l'appli ne les applique pas encore.

- **DIS-01** Sur Windows, le mixeur a un bouton Discord. Il est absent sur les autres systèmes, et sur un Windows trop ancien pour récupérer le son de l'appli.
- **DIS-02** Le bouton montre trois états : arrêté, en connexion, en diffusion.
- **DIS-03** Sans bot enregistré, le bouton ouvre un guide pas à pas : créer le bot chez Discord, coller son code secret, l'inviter sur son serveur. Le guide explique aussi comment couper le bot pour soi seul dans Discord, pour ne pas entendre le son deux fois.
- **DIS-04** Le premier lancement fait choisir un salon vocal dans une liste. Les suivants rejoignent directement le dernier salon.
- **DIS-05** Un menu à côté du bouton permet de changer de salon. Si le salon retenu n'existe plus, la liste s'ouvre d'elle-même.
- **DIS-06** Les joueurs entendent le mixeur tel qu'il sort de l'appareil : volume général, volumes des canaux et canaux coupés compris. Le son continue de sortir sur l'appareil.
- **DIS-07** Seul le son de Resonance est diffusé, jamais celui des autres programmes.
- **DIS-08** Pendant l'écoute d'une piste, dans l'onglet Bibliothèque ou dans le sélecteur de piste, le salon reçoit un silence. La diffusion reprend dès que l'écoute s'arrête.
- **DIS-09** Changer de scène ou d'écran ne coupe pas la diffusion. Fermer l'appli fait sortir le bot du salon.
- **DIS-10** Si la connexion coupe, l'appli réessaie seule pendant une minute, puis arrête la diffusion et prévient l'utilisateur. Le son sur l'appareil ne s'interrompt pas.
- **DIS-11** Le code secret du bot est gardé protégé sur l'appareil. Il n'apparaît ni dans un pack, ni dans `crash.log`, ni dans les infos techniques de « Nous écrire ».
- **DIS-12** Le bot demande seulement à voir les salons, à s'y connecter et à parler. Il n'écoute pas les joueurs.
- **DIS-13** Dans les réglages, « Oublier ce bot » arrête la diffusion, puis efface le code secret et le salon retenu. L'entrée n'apparaît que si un bot est enregistré.

### Transverses (`TRV`)

- **TRV-01** Tout est local et fonctionne hors ligne. Seuls « Nous écrire », le lien de don et la diffusion Discord (D12, à venir) ont besoin du réseau.
- **TRV-02** Une erreur montrée à l'utilisateur s'affiche dans une boîte avec son message, et est notée avec sa pile d'appel dans `crash.log`.
- **TRV-03** Les erreurs non gérées et les tâches en échec non observées sont aussi notées dans `crash.log`, plafonné à 512 Ko.
- **TRV-04** En mode tests de bout en bout, ni visite guidée ni renvoi des messages en attente.

## Écarts connus (`ECA`)

Imperfections de l'existant, acceptées pour l'instant. Un jalon peut les corriger ; ce ne sont pas des régressions à protéger.

- **ECA-01** Retirée (2026-12-29) : les scènes libres sont exportées et importées (D7, IOX-17 à IOX-21).
- **ECA-02** Annuler un export peut laisser un fichier partiel à l'emplacement choisi. Il sera refusé à l'import (IOX-07).
- **ECA-03** Recharger la campagne d'exemple crée une seconde copie de la campagne (IOX-16 prévient seulement).
- **ECA-04** Annuler un import ne revient pas en arrière sur ce qui était déjà importé (IOX-14).
- **ECA-05** Retirée (2026-12-31) : l'interface dit « démarrage auto » partout (D5).

## Au choix du constructeur

- La mise en forme du document (tableaux ou listes), tant que chaque règle garde son identifiant.
- Le rangement fin des règles à l'intérieur d'une section.
- Pour un jalon futur : l'ordre dans lequel figer ces règles par des tests, s'il en décide (approche C).
