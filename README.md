<h1 align="center">
  <img src="src/SpriteForge/Assets/Icons/logo.png" width="32" height="32" alt=""> SpriteForge
</h1>

<p align="center">
  <strong>Installez, mettez à jour et lancez Aseprite sous Windows.</strong><br>
  SpriteForge compile les sources officielles sur votre PC, sans commande à saisir.
</p>

<p align="center">
  <a href="https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe"><img src="https://img.shields.io/badge/T%C3%A9l%C3%A9charger-SpriteForge.exe-FFA84B?style=for-the-badge&amp;logo=github&amp;logoColor=white&amp;labelColor=302B46" alt="Télécharger SpriteForge.exe pour Windows x64"></a>
</p>

<p align="center">
  Windows x64 · Français / English · <a href="https://github.com/driver36099/SpriteForge/releases/latest">Dernière version publiée</a>
</p>

## <img src="src/SpriteForge/Assets/Icons/cube.png" width="16" alt=""> Premier lancement

1. Ouvrez **[SpriteForge.exe](https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe)**. Au premier lancement, sélectionnez **Français** puis **Continuer**, ou gardez **English**.
2. Cliquez sur **Installer Aseprite**, vérifiez le dossier et choisissez **Lire la licence**. Si vous l’acceptez, cliquez sur **Compiler Aseprite**.
3. Quand la compilation est terminée, cliquez sur **Lancer Aseprite**. Vous pourrez ensuite dessiner hors ligne.

> **Vous avez déjà Aseprite, sur Steam ou ailleurs ?** Cliquez directement sur **Lancer Aseprite**. Si votre copie n’apparaît pas, choisissez **Localiser une installation existante** et sélectionnez `aseprite.exe`.

La première compilation prend plusieurs minutes et nécessite Internet. Prévoyez **12 Gio pour compiler et 1 Gio pour installer**, en plus des téléchargements et des éventuels outils Microsoft (jusqu’à 10 Gio).

## <img src="src/SpriteForge/Assets/Icons/notes.png" width="16" alt=""> Pendant la compilation

**Une petite partie ?** À partir de la version 1.4.0, cliquez sur **Jouer** sous la forge pour choisir un jeu. L’installation continue et la progression reste visible.

<p align="center">
  <a href="docs/captures/1.4.0/menu-fr.png"><img src="docs/captures/1.4.0/menu-fr.png" width="570" alt="Choix entre Braise express, Snake et Démineur pendant la configuration de CMake"></a>
</p>

| Mini-jeu | Commandes |
| --- | --- |
| **Braise express** | Sautez avec **Espace**, **↑** ou un clic. Chaque cristal franchi vaut 10 points, chaque étoile 5. |
| **[Snake](docs/captures/1.4.0/snake-fr.png)** | Dirigez le serpent avec les flèches, **ZQSD**, **WASD** ou les boutons à l’écran. Chaque pomme le fait grandir et accélérer. |
| **[Démineur](docs/captures/1.4.0/mines-fr.png)** | Révélez une case avec le clic gauche et placez un drapeau avec le clic droit. Le premier clic est sûr. Au clavier, utilisez les flèches, **Espace** et **F**. |

Le bouton **Jeux** permet de changer de partie sans perdre sa progression pendant la compilation. **P** met en pause Snake et Braise express. **Échap** revient au suivi. La vérification finale ferme les jeux. **Nouveautés** permet de lire les [notes d’Aseprite](docs/captures/1.1.0/releases-progress.png) dans leur langue d’origine.

**Déjà sur la 1.3.0 ?** Dès que la nouvelle version est publiée, ouvrez **Paramètres → Aide → À propos de SpriteForge → Vérifier les mises à jour de SpriteForge**. Choisissez **Installer et redémarrer**. Depuis la 1.2.0 ou une version antérieure, téléchargez le [dernier exécutable](https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe) et remplacez manuellement l’ancien lanceur une fois fermé.

## <img src="src/SpriteForge/Assets/Icons/settings.png" width="16" alt=""> Paramètres et raccourcis

Pour changer de langue sans redémarrer, ouvrez **Settings → General** ou **Paramètres → Général**. Ce réglage concerne uniquement SpriteForge. Les quatre rubriques regroupent les réglages courants et les options avancées se déplient à la demande.

<p align="center">
  <a href="docs/captures/1.2.0/language-fr.png"><img src="docs/captures/1.2.0/language-fr.png" width="48%" alt="Choix du français au démarrage de SpriteForge"></a>
  <a href="docs/captures/1.2.0/build-fr.png"><img src="docs/captures/1.2.0/build-fr.png" width="48%" alt="Les trois profils de compilation et le volet des options avancées"></a>
</p>

| Vous souhaitez… | Dans SpriteForge en français |
| --- | --- |
| Reporter une mise à jour | **Lancer la version actuelle** ouvre la version installée. **Rappel demain** reporte le rappel de 24 h. |
| Installer une mise à jour | Fermez Aseprite et choisissez **Mettre à jour**. SpriteForge vérifie la nouvelle compilation avant de remplacer les fichiers. |
| Revenir à la version précédente | **Paramètres → Aide → Restaurer la version précédente** si la sauvegarde est disponible. |
| Vérifier ou réparer des fichiers | **Paramètres → Aide → Vérifier les fichiers**, puis **Réparer l’installation** si nécessaire. |
| Libérer de l’espace | **Paramètres → Stockage** affiche la taille des téléchargements, des fichiers de compilation et de la sauvegarde avant suppression. |
| Déplacer Aseprite | Dans **Paramètres → Général → Modifier**, choisissez un dossier local vide. Les projets personnels restent à leur emplacement. |

Ces opérations de maintenance concernent les copies compilées par SpriteForge. Pour une copie Steam ou externe, faites les mises à jour depuis son fournisseur. **Oublier l’installation** retire simplement le chemin enregistré.

## <img src="src/SpriteForge/Assets/Icons/advanced.png" width="16" alt=""> Pour aller plus loin

<details>
<summary><strong>Régler la vitesse de compilation et la consommation de mémoire</strong></summary>

Dans [Paramètres → Compilation](docs/captures/1.2.0/build-fr.png), le profil **Équilibré** est sélectionné par défaut. Choisissez **Éco** pour continuer à travailler ou **Performance** pour utiliser davantage de cœurs. Le nombre de tâches simultanées reste limité par les processeurs logiques et la mémoire disponible, même en mode manuel.

Ouvrez les [options avancées de compilation](docs/captures/1.2.0/advanced-fr.png) pour limiter les tâches simultanées ou retrouver le mode **Auto**. L’option **Accélérer les vérifications de CMake** est activée par défaut. Sur la révision vérifiée de libarchive, jusqu’à deux processus auxiliaires exécutent les tests de fonctions C en parallèle. CMake reprend uniquement les résultats déjà obtenus pendant cette compilation.

| Configuration de CMake sur le PC de test | Temps |
| --- | ---: |
| Standard | 205,2 s |
| Optimisée | 125,8 s |

Le gain mesuré de **79,4 secondes** concerne l’étape CMake. Les 325 résultats de détection et les sept en-têtes générés étaient identiques. La durée totale dépend aussi des téléchargements et de la compilation Ninja. [Protocole et résultats](docs/TESTS.md)

</details>

<details>
<summary><strong>Comprendre les mises à jour, les sauvegardes et la reprise</strong></summary>

- Au démarrage, SpriteForge vérifie les [versions stables d’Aseprite](https://github.com/aseprite/aseprite/releases) en arrière-plan. Si une mise à jour est disponible, un extrait des nouveautés apparaît sur l’accueil. Les notes complètes s’ouvrent après la mise à jour.
- Dans **Nouveautés**, sélectionnez une version pour lire ses notes. **Plus anciennes** charge les versions plus anciennes et **Voir sur GitHub** ouvre la publication originale. Les notes consultées restent disponibles hors ligne. Une erreur de téléchargement des notes ne bloque pas la compilation.
- Une mise à jour se prépare dans un dossier séparé. SpriteForge sauvegarde la version précédente, vérifie les fichiers après copie et tente une restauration en cas d’échec. Les fichiers personnels restent à leur place. Si un fichier géré a été modifié localement, SpriteForge en conserve une copie avec le suffixe `.user-` suivi d’un identifiant.
- **Annuler** arrête la compilation. Si l’installateur Microsoft est ouvert, utilisez son propre bouton d’annulation. Après un redémarrage demandé par Windows, rouvrez SpriteForge pour reprendre. Les archives valides sont réutilisées, mais la compilation peut recommencer.
- Dans **Paramètres → Stockage → Cache et nettoyage automatique**, cochez **Conserver les fichiers de compilation pour réparer hors ligne** pour permettre une réparation locale. Cette option est désactivée par défaut et peut occuper plusieurs gigaoctets.
- **SpriteForge** vérifie ses propres versions séparément des mises à jour d’Aseprite. Le contrôle au démarrage est activé par défaut dans **Paramètres → Aide → À propos de SpriteForge**. Cliquez sur l’annonce en haut de la fenêtre pour lire les nouveautés. Si la clé de publication est intégrée, choisissez **Installer et redémarrer** ou activez le redémarrage automatique dans les paramètres. Le lanceur vérifie la signature avant de remplacer son exécutable. Les versions sans clé proposent **Voir sur GitHub** pour ouvrir la [publication officielle](https://github.com/driver36099/SpriteForge/releases).

</details>

<details>
<summary><strong>Résoudre un problème d’installation</strong></summary>

| Symptôme | Solution |
| --- | --- |
| La progression reste à 25 % | Ouvrez **Afficher le journal**. Si les tests CMake défilent, la configuration avance. Dix minutes sans sortie interrompent cette étape. |
| CMake échoue | Vérifiez MSVC et le SDK Windows 26100. Dans **Compilation → Options avancées de compilation**, désactivez **Accélérer les vérifications de CMake** pour réessayer la configuration standard, puis essayez **Utiliser une version portable de CMake**. |
| Ninja manque de mémoire | Choisissez **Éco** ou réduisez le nombre de **Tâches simultanées**. |
| GitHub est indisponible | En cas de limitation, consultez l’heure de reprise dans **Détails**. Une copie déjà installée reste accessible. |
| Une archive est invalide | Dans **Paramètres → Stockage**, videz le cache des téléchargements, puis réessayez. |
| Le dossier est refusé | Avec **Changer de dossier**, choisissez un dossier local vide, accessible en écriture et sans lien symbolique ni jonction. |
| Un fichier est verrouillé | Enregistrez votre travail, fermez Aseprite et relancez l’opération. |
| La procédure de compilation a changé | Vérifiez les [instructions officielles](https://github.com/aseprite/aseprite/blob/main/INSTALL.md) et cherchez une version compatible de SpriteForge. |

Pour diagnostiquer une erreur, ouvrez **Paramètres → Aide → Diagnostic et journaux → Exporter les journaux**. Les journaux peuvent contenir des chemins personnels. Relisez-les avant de les partager. SpriteForge ne les envoie pas automatiquement.

</details>

<details>
<summary><strong>Retrouver les fichiers sur le disque</strong></summary>

Ouvrez `%LOCALAPPDATA%\SpriteForge` dans l’Explorateur Windows.

| Emplacement | Contenu |
| --- | --- |
| `Aseprite\` | Installation par défaut, modifiable via **Changer de dossier** |
| `Cache\` · `Tools\` | Archives vérifiées par SHA-256 et outils portables |
| `Build\` · `Temp\` | Compilations locales et fichiers temporaires |
| `Backups\` | Copie précédente et préférences sauvegardées |
| `Logs\` | Journaux locaux, jusqu’à 12 fichiers d’environ 8 Mio |
| `settings.json` · `shortcuts.json` | Préférences, reprise et raccourcis gérés |
| `installation.json` · `transaction.json` | Version, dépendances, inventaire, empreintes et récupération |
| `latest.json` · `notes-*.json` | Dernière version stable connue et historique des notes |

**Désinstaller Aseprite** retire les fichiers gérés et les raccourcis créés par SpriteForge. Les outils de développement partagés et les projets personnels sont conservés.

</details>

<details>
<summary><strong>Examiner la chaîne de compilation d’Aseprite</strong></summary>

La configuration testée utilise Windows 11 x64. Windows 10 x64 reste à valider. Pour chaque version, SpriteForge contrôle les instructions Windows du tag et la révision de `laf` avant de sélectionner Skia.

| Composant | Configuration vérifiée |
| --- | --- |
| Sources | Archive officielle `Aseprite-v…-Source.zip` avec sous-modules, [version 1.3.18.7](https://github.com/aseprite/aseprite/releases/tag/v1.3.18.7) |
| Compilateur | Visual Studio 2022 Build Tools, MSVC v143 x64 et SDK Windows 10.0.26100.0 |
| Outils | CMake ≥ 3.20 et Ninja ≥ 1.10 |
| Rendu | [Skia m124-08a5439a6b](https://github.com/aseprite/skia/releases/tag/m124-08a5439a6b) pour Windows x64 |
| Options | `RelWithDebInfo`, `LAF_BACKEND=skia`, runtime C++ statique |

L’archive contient les sous-modules nécessaires. Vous pouvez donc compiler sans installer Git. SpriteForge détecte les outils Visual Studio avec `vswhere`, vérifie les fichiers du SDK et propose les outils manquants. Seul l’installateur Microsoft demande des droits d’administrateur.

Le lanceur vérifie la version de Skia dans `laf/misc/skia-tag.txt` après extraction. Il prépare un environnement de compilation x64 avec `VsDevCmd`, sans modifier le `PATH` du système. Les tests temporaires optimisés utilisent la configuration Release de CMake. Le programme final garde les [options du tag officiel](https://github.com/aseprite/aseprite/blob/v1.3.18.7/INSTALL.md).

</details>

<details>
<summary><strong>Compiler et tester SpriteForge depuis les sources</strong></summary>

Le lanceur utilise **C#, WPF et .NET 10**. L’exécutable distribué inclut déjà .NET. Pour modifier le lanceur, installez le SDK .NET 10 x64 sous Windows et ouvrez PowerShell à la racine du dépôt.

```powershell
.\build.ps1
```

Le script compile [la solution](SpriteForge.sln) et exécute les tests hors ligne. Pour générer l’exécutable autonome `dist\SpriteForge.exe`, utilisez la commande suivante. Elle relance également les tests.

```powershell
.\publish.ps1
```

La première publication récupère les composants Microsoft via NuGet. Les ressources graphiques sont déjà incluses. Pour les régénérer, exécutez `dotnet run --project scripts\Art -c Release`.

[Interface WPF](src/SpriteForge) · [Moteur de compilation](src/SpriteForge.Core) · [Tests](tests) · [Validation de la version 1.4.0](docs/TESTS-1.4.0.md) · [Guide de publication](docs/PUBLICATION.md)

</details>

---

SpriteForge est un projet indépendant, sans affiliation avec Igara Studio. Le lanceur ne contient aucune copie précompilée d’Aseprite. Réservez votre compilation à un usage personnel et ne redistribuez ni l’exécutable d’Aseprite ni ses sauvegardes. [Licence d’Aseprite](https://github.com/aseprite/aseprite/blob/main/EULA.txt) · [Licences des composants](THIRD_PARTY_NOTICES.md)
