# Journal des modifications

Ce fichier suit [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/). Le dernier nombre d'une version compte les commits.

## [1.4.490] - 2026-12-31

### Ajouté

- La sauvegarde complète contient les scènes libres, avec leur icône, leur étoile, leurs canaux et leur audio. L'import les recrée à la suite de celles qui existent.
- Niveau d'export « Scènes libres », pour les partager toutes ou une seule.

### Corrigé

- Une nouvelle scène libre se place toujours en dernier.
- Changer seulement l'icône de la scène libre par défaut ne change plus son nom enregistré.
- Le réglage qui lance un canal à l'ouverture de sa scène s'appelle « Démarrage auto » partout.
- Windows : les pads des effets et leur nom ne sont plus coupés quand la fenêtre est étroite.

## [1.3.414] - 2026-12-29

### Ajouté

- Plusieurs scènes libres, hors campagne, avec une icône et une étoile de favorite. Le bouton feu de camp du mixeur ouvre les favorites, la liste complète, la création et le retour à la scène de campagne.
- Volume général du mixeur, retenu d'un lancement à l'autre, sans toucher au volume des canaux.
- Effets ponctuels : chaque appui rejoue le son depuis le début.
- Couper un canal en touchant la valeur de son volume.
- Barre de progression sur les canaux qui ne bouclent pas.
- Recherche par titre dans la Bibliothèque et dans le choix d'une piste, sans tenir compte des accents ni des majuscules.
- Windows : raccourcis clavier du mixeur pour changer de scène, tout lancer, tout éteindre, tout arrêter et régler le volume général.
- Formulaire « Nous écrire » dans les Paramètres, sans compte ni e-mail, envoyé plus tard si l'appareil est hors connexion.
- Partage du journal d'erreurs depuis les Paramètres.

### Modifié

- Mixeur repensé : ambiances et effets séparés, tranches façon console, pads pour les effets et une seule barre d'actions pour le canal choisi.
- « Tout lancer » ne lance plus que les ambiances, plus les effets.
- Fondu croisé entre deux scènes, sans blanc.
- Campagnes, Bibliothèque et Paramètres prennent le style du mixeur. Les lignes et les canaux se rangent par un appui long, et la sélection multiple de la Bibliothèque aussi.

### Corrigé

- Boucle et fondus rétablis sur les données venant d'une ancienne version.
- Les canaux d'une piste supprimée de la Bibliothèque quittent le mixeur au lieu de continuer à jouer.
- Couleurs mises à jour partout après un changement de thème, barre de titre de Windows comprise.
- Bibliothèque : filtre correct après un changement de langue, et boutons d'import plus coupés sur téléphone.
- La taille de stockage s'écrit avec le séparateur décimal de la langue de l'appli.
- Une erreur inattendue affiche un message au lieu de fermer l'appli.

### Retiré

- Bibliothèque de sorts, déjà masquée. Les anciens packs qui en contiennent s'importent toujours.
