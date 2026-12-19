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
  Windows x64 · Interface en anglais · <a href="https://github.com/driver36099/SpriteForge/releases/latest">Dernière version</a>
</p>

## <img src="src/SpriteForge/Assets/Icons/cube.png" width="16" alt=""> Premier lancement

1. Téléchargez **[SpriteForge.exe](https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe)** et ouvrez-le.
2. Cliquez sur **Install Aseprite**. Vérifiez le dossier et lisez la licence avec **Read EULA**. Si vous l’acceptez, cliquez sur **Build Aseprite**.
3. Quand la compilation est terminée, cliquez sur **Launch Aseprite**. Vous pourrez ensuite dessiner hors ligne.

> **Vous avez déjà Aseprite, sur Steam ou ailleurs ?** Ouvrez SpriteForge et cliquez directement sur **Launch Aseprite**. Si votre copie n’apparaît pas, choisissez **Locate Existing Installation** et sélectionnez `aseprite.exe`.

La première compilation prend plusieurs minutes et nécessite Internet. Prévoyez **12 Gio pour compiler et 1 Gio pour installer**, en plus des téléchargements et des éventuels outils Microsoft (jusqu’à 10 Gio).

## <img src="src/SpriteForge/Assets/Icons/notes.png" width="16" alt=""> Pendant la compilation

Ouvrez **What's New** pour lire les nouveautés et les correctifs de chaque version. L’étape en cours et le pourcentage restent visibles. **Back to progress** vous ramène au suivi détaillé.

<p align="center">
  <a href="docs/captures/1.1.0/configuring.png"><img src="docs/captures/1.1.0/configuring.png" width="48%" alt="Les étapes de compilation et le bouton What's New dans SpriteForge"></a>
  <a href="docs/captures/1.1.0/releases-progress.png"><img src="docs/captures/1.1.0/releases-progress.png" width="48%" alt="Les correctifs d’Aseprite et la progression de CMake affichés ensemble"></a>
</p>

## <img src="src/SpriteForge/Assets/Icons/settings.png" width="16" alt=""> Au quotidien

| Vous souhaitez… | Dans SpriteForge |
| --- | --- |
| Reporter une mise à jour | **Launch Current Version** ouvre la version installée. **Remind Me Later** reporte le rappel de 24 h. |
| Installer une mise à jour | Fermez Aseprite et choisissez **Update Now**. SpriteForge vérifie la nouvelle compilation avant de remplacer les fichiers. |
| Revenir à la version précédente | **Settings → Maintenance → Restore previous version** si la sauvegarde est disponible. |
| Vérifier ou réparer des fichiers | **Settings → Maintenance → Verify installation**, puis **Repair installation** si nécessaire. |
| Libérer de l’espace | **Settings → Storage** affiche la taille des téléchargements, des fichiers de compilation et de la sauvegarde avant suppression. |
| Déplacer Aseprite | Dans **Settings → General → Change installation directory**, choisissez un dossier local vide. Les projets personnels restent à leur emplacement. |

Ces opérations de maintenance concernent les copies compilées par SpriteForge. Pour une copie Steam ou externe, faites les mises à jour depuis son fournisseur. **Forget installation** oublie simplement son chemin.

## <img src="src/SpriteForge/Assets/Icons/advanced.png" width="16" alt=""> Pour aller plus loin

<details>
<summary><strong>Régler la vitesse de compilation et la consommation de mémoire</strong></summary>

Dans [Settings → Build](docs/captures/1.1.0/settings-1.png), le profil **Balanced** est sélectionné par défaut. Choisissez **Eco** pour continuer à travailler ou **Performance** pour utiliser davantage de cœurs. Le nombre de tâches simultanées reste limité par les processeurs logiques et la mémoire disponible, même en mode manuel.

**Optimize CMake checks** est activé par défaut. Sur la révision vérifiée de libarchive, jusqu’à deux processus auxiliaires exécutent les tests de fonctions C en parallèle. CMake reprend uniquement les résultats déjà obtenus pendant cette compilation.

| Configuration de CMake sur le PC de test | Temps |
| --- | ---: |
| Standard | 205,2 s |
| Optimisée | 125,8 s |

Le gain mesuré de **79,4 secondes** concerne l’étape CMake. Les 325 résultats de détection et les sept en-têtes générés étaient identiques. La durée totale dépend aussi des téléchargements et de la compilation Ninja. [Protocole et résultats](docs/TESTS.md)

</details>

<details>
<summary><strong>Comprendre les mises à jour, les sauvegardes et la reprise</strong></summary>

- Au démarrage, SpriteForge vérifie les [versions stables d’Aseprite](https://github.com/aseprite/aseprite/releases) en arrière-plan. Si une mise à jour est disponible, un extrait des nouveautés apparaît sur l’accueil. Les notes complètes s’ouvrent après la mise à jour.
- Dans **What's New**, sélectionnez une version pour lire ses notes. **Older releases** charge les versions plus anciennes et **View on GitHub** ouvre la publication originale. Les notes consultées restent disponibles hors ligne. Une erreur de téléchargement des notes ne bloque pas la compilation.
- Une mise à jour se prépare dans un dossier séparé. SpriteForge sauvegarde la version précédente, vérifie les fichiers après copie et tente une restauration en cas d’échec. Les fichiers personnels restent à leur place. Si un fichier géré a été modifié localement, SpriteForge en conserve une copie avec le suffixe `.user-` suivi d’un identifiant.
- **Cancel** arrête la compilation. Si l’installateur Microsoft est ouvert, utilisez son propre bouton d’annulation. Après un redémarrage demandé par Windows, rouvrez SpriteForge pour reprendre. Les archives valides sont réutilisées, mais la compilation peut recommencer.
- **Keep build files for offline repair** conserve les fichiers nécessaires à une réparation locale. Cette option est désactivée par défaut et peut occuper plusieurs gigaoctets.
- Pour mettre à jour **SpriteForge lui-même**, téléchargez le nouvel exécutable depuis les [Releases](https://github.com/driver36099/SpriteForge/releases). La version 1.1.0 est livrée sans signature Authenticode et la mise à jour automatique du lanceur est désactivée.

</details>

<details>
<summary><strong>Résoudre un problème d’installation</strong></summary>

| Symptôme | Solution |
| --- | --- |
| La progression reste à 25 % | Ouvrez **Show Logs**. Si les tests CMake défilent, la configuration avance. Dix minutes sans sortie interrompent cette étape. |
| CMake échoue | Vérifiez MSVC et le SDK Windows 26100. Dans **Settings → Build**, désactivez **Optimize CMake checks** pour réessayer la configuration standard, puis essayez **Use a portable copy of CMake**. |
| Ninja manque de mémoire | Choisissez **Eco** ou réduisez **Maximum parallel compilation jobs**. |
| GitHub est indisponible | En cas de limitation, consultez l’heure de reprise dans **Show Details**. Une copie déjà installée reste accessible. |
| Une archive est invalide | Dans **Settings → Storage**, videz le cache des téléchargements, puis réessayez. |
| Le dossier est refusé | Avec **Change Install Location**, choisissez un dossier local vide, accessible en écriture et sans lien symbolique ni jonction. |
| Un fichier est verrouillé | Enregistrez votre travail, fermez Aseprite et relancez l’opération. |
| La procédure de compilation a changé | Vérifiez les [instructions officielles](https://github.com/aseprite/aseprite/blob/main/INSTALL.md) et cherchez une version compatible de SpriteForge. |

Pour diagnostiquer une erreur, ouvrez **Settings → Maintenance → Export diagnostic logs**. Les journaux peuvent contenir des chemins personnels. Relisez-les avant de les partager. SpriteForge ne les envoie pas automatiquement.

</details>

<details>
<summary><strong>Retrouver les fichiers sur le disque</strong></summary>

Ouvrez `%LOCALAPPDATA%\SpriteForge` dans l’Explorateur Windows.

| Emplacement | Contenu |
| --- | --- |
| `Aseprite\` | Installation par défaut, modifiable via **Change Install Location** |
| `Cache\` · `Tools\` | Archives vérifiées par SHA-256 et outils portables |
| `Build\` · `Temp\` | Compilations locales et fichiers temporaires |
| `Backups\` | Copie précédente et préférences sauvegardées |
| `Logs\` | Journaux locaux, jusqu’à 12 fichiers d’environ 8 Mio |
| `settings.json` · `shortcuts.json` | Préférences, reprise et raccourcis gérés |
| `installation.json` · `transaction.json` | Version, dépendances, inventaire, empreintes et récupération |
| `latest.json` · `notes-*.json` | Dernière version stable connue et historique des notes |

**Uninstall Aseprite** retire les fichiers gérés et les raccourcis créés par SpriteForge. Les outils de développement partagés et les projets personnels sont conservés.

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

[Interface WPF](src/SpriteForge) · [Moteur de compilation](src/SpriteForge.Core) · [Tests](tests) · [Rapport de validation](docs/TESTS.md) · [Guide de publication](docs/PUBLICATION.md)

</details>

---

SpriteForge est un projet indépendant, sans affiliation avec Igara Studio. Le lanceur ne contient aucune copie précompilée d’Aseprite. Réservez votre compilation à un usage personnel et ne redistribuez ni l’exécutable d’Aseprite ni ses sauvegardes. [Licence d’Aseprite](https://github.com/aseprite/aseprite/blob/main/EULA.txt) · [Licences des composants](THIRD_PARTY_NOTICES.md)
