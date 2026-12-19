# SpriteForge 1.1.0

[![Download SpriteForge](https://img.shields.io/badge/Download-SpriteForge.exe-orange?style=for-the-badge&logo=github)](https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe)

SpriteForge est un lanceur indépendant Windows x64, écrit en C# avec .NET 10 et WPF. Son interface est en anglais. Il télécharge les sources d’une version stable d’Aseprite et les compile sur votre ordinateur pour votre usage personnel.

**Lancer SpriteForge** — Double-cliquez sur [dist/SpriteForge.exe](https://github.com/driver36099/SpriteForge/releases/latest/download/SpriteForge.exe). Ce fichier se suffit à lui-même. Vous pouvez le déplacer dans le dossier de votre choix. Le premier lancement extrait les bibliothèques .NET dans le cache Windows de l’utilisateur. Le SDK et Visual Studio ne sont pas requis pour ouvrir le lanceur. Cette version ne porte pas de signature Authenticode d’éditeur.

**Licence** — Avant toute compilation, consultez le [contrat d’Aseprite](https://github.com/aseprite/aseprite/blob/main/EULA.txt), en particulier les sections 2(b) et 2(g). Conservez votre compilation pour votre usage personnel. Ne distribuez ni le résultat ni les sauvegardes. SpriteForge n’est pas affilié à Igara Studio. Le lanceur n’inclut aucun exécutable ni aucune ressource graphique d’Aseprite.

## Première utilisation

1. Si une copie d’Aseprite existe, utilisez **Launch Aseprite**. Le lanceur cherche dans le dossier mémorisé, le dossier par défaut, les emplacements Windows courants et les bibliothèques Steam locales. **Locate Existing Installation** permet de choisir un dossier ou directement le fichier aseprite.exe. Le programme contrôle ses informations de version Windows et son dossier de données. Une installation externe est en lecture seule. **Forget installation** oublie le chemin.
2. Pour une compilation locale, choisissez éventuellement **Change Install Location** et sélectionnez un dossier vide sur un disque local accessible en écriture. Le choix initial est %LOCALAPPDATA%\SpriteForge\Aseprite.
3. Cliquez sur **Install Aseprite**. Lisez le récapitulatif, les licences et les estimations d’espace. **Read EULA** ouvre le contrat de la version sélectionnée. **Build Aseprite** confirme le téléchargement, la préparation des dépendances et la compilation. Répondez aux éventuelles fenêtres Microsoft et Windows.
4. Laissez le PC travailler. **Show Logs** affiche le journal. Le pourcentage repose sur des étapes pondérées, les octets reçus, les tâches Ninja et les fichiers copiés. L’estimation porte sur l’étape mesurable. CMake affiche ses vrais contrôles sans inventer un décompte. **Cancel** demande l’arrêt de la compilation. Si le programme d’installation Microsoft est actif, utilisez sa propre commande d’annulation. Le lanceur attend sa fin pour protéger les composants partagés.
5. Le lanceur contrôle le produit compilé puis l’installation finale. Cliquez sur **Launch Aseprite**. Le lanceur attend une fenêtre réactive avant de se fermer. Hors ligne, une copie déjà installée reste accessible. Aseprite n’est jamais ouvert automatiquement au démarrage du lanceur.

## Configuration et stockage

**Settings → General** permet de changer de dossier, de l’ouvrir, de créer les raccourcis du Bureau et du menu Démarrer, de désactiver les animations et de rechercher les mises à jour. Pour déplacer une installation gérée, choisissez un dossier vide. Seuls les fichiers gérés sont déplacés. Vos autres fichiers restent à leur emplacement initial.

**Build** propose Eco, Balanced et Performance. Les profils sélectionnent environ un tiers, deux tiers ou la totalité des processeurs logiques, dans la limite de la mémoire disponible. Une valeur manuelle reste plafonnée par le matériel. Laissez **Keep build files for offline repair** activé si vous souhaitez réutiliser les sorties de compilation. Cette option consomme plusieurs gigaoctets et est désactivée initialement. **Use a portable copy of CMake** permet de demander une copie officielle locale de CMake si l’outil système rencontre une difficulté.

**Settings → Build → Optimize CMake checks** est activé par défaut, y compris pour un profil créé avec la version 1.0.0. Les essais temporaires de CMake utilisent [la configuration Release](https://cmake.org/cmake/help/latest/variable/CMAKE_TRY_COMPILE_CONFIGURATION.html). La compilation d’Aseprite conserve RelWithDebInfo. Si les scripts de libarchive correspondent à la révision vérifiée, jusqu’à deux processus CMake supplémentaires testent les fonctions C dans des dossiers séparés en respectant le plafond de tâches. Seuls les résultats déjà terminés de cette compilation sont repris. Pour revenir à la procédure classique, désactivez cette case avant la prochaine compilation.

**Storage** calcule les tailles et propose de libérer le cache, les dossiers de compilation privés ou la version précédente. Une confirmation indique le volume récupérable. Vider les téléchargements ne désinstalle aucun composant partagé.

**Maintenance** propose la vérification des empreintes, la réparation, la restauration, la localisation, la désinstallation et l’export des journaux. Réparer réutilise une compilation conservée si son inventaire correspond, sinon le programme propose une nouvelle compilation du même tag stable. L’export ZIP peut contenir des chemins personnels. Relisez-le avant de le transmettre. Aucun journal n’est envoyé automatiquement.

**About** présente les versions, les licences et les liens officiels. Les mises à jour du lanceur sont désactivées en l’absence de dépôt et de clé publique de production. Les [instructions de publication](docs/PUBLICATION.md) décrivent leur activation.

Les données sont stockées dans **%LOCALAPPDATA%\SpriteForge**.

| Emplacement | Rôle |
| --- | --- |
| Aseprite | Installation par défaut, déplaçable |
| Cache | Archives identifiées par SHA-256, chemin configurable |
| Build | Arbres de compilation privés et sorties conservées |
| Tools | Outils portables |
| Backups | Dernière copie de retour arrière et préférences sauvegardées |
| Logs | Journaux rotatifs, jusqu’à 12 fichiers d’environ 8 Mio |
| Temp | Vérifications, installateurs et mises à jour temporaires |
| settings.json | Options et reprise de compilation |
| installation.json | Version, tag, type, chemin, date, dépendances, inventaire et SHA-256 |
| shortcuts.json | Empreintes des raccourcis gérés |
| latest.json | Métadonnées de la dernière réponse stable avec ETag |
| notes-1.json, notes-2.json… | Notes de version consultées, dates et ETag par page |
| transaction.json | Journal temporaire de remplacement et de récupération |

## Mises à jour et reprise

À chaque ouverture, SpriteForge consulte les [publications GitHub officielles](https://github.com/aseprite/aseprite/releases) en arrière-plan. Les brouillons et les préversions sont ignorés. **Update Now** lance une nouvelle compilation, **Launch Current Version** ouvre la version installée et **Remind Me Later** reporte la proposition de 24 heures. **What’s New** permet de relire les notes et de retrouver la proposition.

Quand une nouvelle version est détectée, SpriteForge affiche un extrait sur l’accueil et charge les notes des versions stables en arrière-plan depuis [l’API des publications GitHub](https://docs.github.com/en/rest/releases/releases#list-releases). Le récapitulatif de mise à jour reprend les premières modifications. Pendant la compilation, **What's New** garde l’étape et le pourcentage visibles. **Back to progress** ou Échap ramène au suivi détaillé. Après la mise à jour, les notes de la version installée s’ouvrent avec le bouton **Launch Aseprite**.

Cliquez sur une version dans la liste pour lire ses notes dans l’ordre choisi par les auteurs. **Older releases** charge la page suivante. Chaque page contient jusqu’à 30 publications avant filtrage. **View on GitHub** ouvre la publication correspondante dans votre navigateur. Les notes déjà enregistrées restent disponibles hors ligne. Une erreur de récupération des notes n’interrompt ni la compilation ni le lancement d’Aseprite.

Fermez Aseprite avant le remplacement. Une nouvelle compilation est effectuée dans un dossier séparé. Le programme vérifie la version et les ressources, sauvegarde les fichiers existants, remplace les fichiers gérés et contrôle les empreintes après écriture. Les fichiers personnels non répertoriés restent en place. Une modification locale d’un fichier géré est préservée avec un suffixe .user- suivi d’un identifiant si son remplacement est nécessaire. Le profil de travail d’Aseprite, notamment ses scripts et extensions utilisateur, n’est pas supprimé.

En cas d’erreur pendant le remplacement, SpriteForge restaure la copie précédente. S’il est interrompu brutalement, la récupération est tentée à la réouverture. Si le programme d’installation Microsoft exige un redémarrage, la reprise vérifie les composants et réutilise les archives valides. Une compilation interrompue peut repartir de la configuration. Les projets et les outils de développement partagés ne sont jamais visés par la désinstallation.

## Matrice technique vérifiée

- Windows 11 x64 avec MSVC v143 x64, Visual Studio 2022 Build Tools et SDK Windows 10.0.26100.0. Le lanceur cible aussi Windows 10 x64, sous réserve de compatibilité des composants. La compilation sur ce système n’a pas été testée.
- [Aseprite 1.3.18.7](https://github.com/aseprite/aseprite/releases/tag/v1.3.18.7) et [instructions du tag](https://github.com/aseprite/aseprite/blob/v1.3.18.7/INSTALL.md). La version précédente 1.3.18.6 a également été compilée. Le suffixe local -dev vient du fichier src/ver/CMakeLists.txt de l’archive officielle.
- L’archive officielle Aseprite-v…-Source.zip fournit les sous-modules. SpriteForge ne compile ni la branche main ni l’archive générique du dépôt. Git n’est pas nécessaire à ce parcours. Les sources utilisent le runtime C++ statique.
- Pour chaque tag, le lanceur vérifie les instructions Windows et le commit de laf, lit misc/skia-tag.txt puis contrôle à nouveau le fichier extrait. La procédure prise en charge utilise [Skia m124-08a5439a6b](https://github.com/aseprite/skia/releases/tag/m124-08a5439a6b) Windows Release x64. Le paquet historique ne porte pas d’empreinte dans l’API. SpriteForge épingle l’empreinte de l’archive officielle vérifiée. Un changement de procédure ou une autre branche exige une révision du lanceur.
- Détection par vswhere, contrôle des fichiers du SDK, CMake 3.20 ou plus récent et Ninja 1.10 ou plus récent. Si nécessaire, téléchargement officiel de [CMake](https://github.com/Kitware/CMake/releases), de [Ninja](https://github.com/ninja-build/ninja/releases) et de [Microsoft Build Tools](https://visualstudio.microsoft.com/downloads/). Les archives portables doivent fournir un digest. L’installateur Microsoft doit réussir WinVerifyTrust et le contrôle de l’éditeur. Seul cet installateur demande une élévation.
- Prévoir environ 12 Gio sur le volume de compilation et 1 Gio pour la destination, auxquels s’ajoutent les téléchargements et jusqu’à 10 Gio estimés pour les outils Microsoft s’ils manquent. La vérification additionne les besoins d’un même lecteur.
- Génération x64 dans un environnement local VsDevCmd avec CMake, Ninja, RelWithDebInfo et LAF_BACKEND=skia. Les paramètres et le PATH du système ne sont pas modifiés par le lanceur.

## Dépannage

| Symptôme | Action conseillée |
| --- | --- |
| GitHub unavailable | Lire l’heure de reprise dans Show Details. Attendre la fin de la limitation avant de relancer la vérification. |
| CMake s’interrompt ou reste silencieux | Vérifier le SDK 26100 et MSVC v143. Désactiver Optimize CMake checks pour réessayer la configuration standard, puis essayer le CMake portable. Dix minutes sans aucune sortie interrompent la configuration. |
| Ninja manque de mémoire | Choisir Eco ou diminuer le nombre de tâches. |
| Dossier refusé | Choisir un dossier local vide et accessible en écriture, sans lien symbolique ni jonction. |
| Archive invalide | Consulter les journaux puis relancer le téléchargement depuis la source officielle. |
| Fichier verrouillé | Fermer Aseprite et réessayer après avoir sauvegardé le travail. |
| Version inconnue | Consulter les instructions du tag et mettre à niveau SpriteForge quand une procédure compatible est disponible. |

## Construire, tester et publier

Le projet comprend une solution Visual Studio, un cœur .NET séparé, l’interface WPF, deux programmes de validation, le générateur graphique et un outil de signature facultatif. Il n’utilise aucun navigateur embarqué, serveur, service, compte ou système de télémétrie.

Sur Windows avec le SDK .NET 10 x64, exécuter depuis ce dossier dans PowerShell les commandes suivantes.

~~~powershell
.\build.ps1
.\publish.ps1
~~~

Le premier script compile la solution et exécute la suite de contrôles sans télécharger Aseprite. Le second produit un exécutable win-x64 autonome compressé. Le trimming reste désactivé pour WPF. Les packs Microsoft nécessaires à la première publication sont restaurés par NuGet. Le générateur graphique se relance si besoin avec **dotnet run --project scripts\Art -c Release** depuis la racine. Les PNG et l’icône sont déjà dans le projet.

Le [rapport de validation](docs/TESTS.md) détaille les essais réalisés, les limites et les commandes de reproduction. Voir également les [notices](THIRD_PARTY_NOTICES.md) et le [guide de publication](docs/PUBLICATION.md).

Sur le poste de développement initial, le SDK et les packs Microsoft sont également disponibles dans C:\dev\.work. Les scripts les détectent si aucun SDK 10 global n’est disponible. Ces composants restent hors de l’archive des sources et ne servent pas à exécuter le lanceur.
