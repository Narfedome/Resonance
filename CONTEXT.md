# Resonance

Resonance est un mixeur d'ambiances sonores pour meneur de jeu de rôle : il prépare des scènes de sons par campagne, puis les joue en partie. Ce glossaire fixe les mots du domaine ; les règles de comportement sont dans la spec (`docs/specs/2026-12-02-resonance-design.md`).

## Langage

### Campagnes et scènes

**Campagne** :
Ensemble de chapitres préparés pour une même histoire de jeu.

**Chapitre** :
Subdivision d'une campagne, qui regroupe des scènes.
_À éviter_ : session, séance

**Scène** :
Ensemble de canaux joués ensemble dans le mixeur ; une seule scène est chargée à la fois.

**Scène libre** :
Scène qui n'appartient à aucun chapitre, rejouable dans n'importe quelle partie ; elle a une icône.
_À éviter_ : scène hors campagne

**Favorite** :
Scène libre épinglée dans le menu du feu de camp du mixeur.

### Bibliothèque

**Piste** :
Fichier audio de la bibliothèque, avec son titre, sa pochette, sa durée et sa catégorie. Une même piste peut servir dans plusieurs canaux.
_À éviter_ : track, son, morceau

**Catégorie** :
Étiquette qui range les pistes ; une piste en a au plus une. « Aucune catégorie » n'est pas une catégorie.
_À éviter_ : dossier, tag

**Empreinte** :
Identité du contenu d'un fichier audio : deux pistes de même empreinte partagent le même fichier stocké.
_À éviter_ : hash

**Doublon** :
Fichier importé dont l'empreinte existe déjà dans la bibliothèque.

### Mixeur

**Canal** :
Une piste placée dans une scène, avec ses propres réglages : volume, boucle, fondus, démarrage auto, effet ponctuel.
_À éviter_ : piste de scène, channel, strip

**Ambiance** :
Famille de canaux qui bouclent, musique comprise.

**Effet** :
Famille de canaux joués une fois. Le réglage « effet ponctuel » range un canal dans cette famille.
_À éviter_ : one-shot, SFX

**Démarrage auto** :
Réglage d'un canal qui le lance à l'ouverture de sa scène.
_À éviter_ : lecture automatique, autoplay

**Arrêter** :
Interrompre la lecture d'un canal tout de suite.

**Éteindre** :
Arrêter un canal par un fondu de sortie.

**Couper** :
Rendre un canal muet sans arrêter sa lecture.

**Volume du canal** :
Volume propre à un canal, enregistré avec la scène.

**Volume général** :
Volume appliqué par-dessus tous les canaux sans modifier le volume de chacun.
_À éviter_ : master

### Discord

**Diffusion** :
Envoi du son de Resonance dans un salon vocal Discord, en plus de sa sortie sur l'appareil.
_À éviter_ : stream, cast, partage

**Bot** :
Compte automatique que l'utilisateur crée chez Discord et qui joue la diffusion dans le salon.

**Salon** :
Salon vocal Discord que le bot rejoint pour la diffusion.
_À éviter_ : canal (Discord), serveur

**Écoute** :
Lecture d'une piste depuis la bibliothèque, pour la reconnaître, hors de toute scène.
_À éviter_ : aperçu, préécoute

### Partage et accueil

**Pack** :
Fichier `.dmpack` produit par l'export, qui contient, selon son niveau, une campagne, des scènes libres, la bibliothèque ou le tout.
_À éviter_ : archive, sauvegarde (pour le fichier)

**Accueil** :
Les cinq écrans montrés au premier lancement.
_À éviter_ : onboarding

**Visite guidée** :
Série de bulles qui présente un écran à la première arrivée dessus.
_À éviter_ : tour, tutoriel
