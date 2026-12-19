# Rapport de validation de SpriteForge 1.0.0

Essais effectués le 19 décembre 2026 sous Windows 11 x64, version système 10.0.26300, avec 12 processeurs logiques et environ 32 Gio de RAM. Le SDK .NET 10.0.405 et ses packs 10.0.16 ont été préparés dans le dossier de travail. Le système disposait initialement des runtimes .NET 9 et d’aucun SDK .NET global.

## Livrable contrôlé

| Caractéristique | Mesure |
| --- | --- |
| Chemin dans le projet | dist\SpriteForge.exe |
| Taille | 61 677 818 octets, soit 58,82 Mio |
| SHA-256 | 27A89731C41757F81A88054BD603CA5048E4BCCFCC06AE8312C39DFA6A79AC8A |
| Publication | Windows x64, autonome, fichier unique compressé avec extraction locale des bibliothèques, sans trimming |
| Signature éditeur du lanceur | Absente |
| Reproductibilité sur ce poste | Deux publications finales ont donné la même longueur et la même empreinte |

## Mesures du lanceur

Chaque essai lance le fichier publié et attend une fenêtre principale intitulée SpriteForge. Après six secondes de stabilisation, le test relève le temps processeur sur environ douze secondes puis les compteurs du processus. Chaque fenêtre a répondu à la fermeture avec un code de sortie nul. Les compilateurs et les autres processus ne sont pas inclus dans les compteurs.

| Essai | Ouverture | Mémoire résidente | Octets privés convertis en Mio | CPU moyen sur 12 processeurs |
| --- | ---: | ---: | ---: | ---: |
| Première ouverture de ce binaire | 27,675 s | 127,8 Mio | 58,1 Mio | 0,47 % |
| Ouverture suivante | 0,804 s | 117,9 Mio | 54,9 Mio | 0,33 % |
| PATH réduit à System32, DOTNET_ROOT retiré | 0,824 s | 127,7 Mio | 58,5 Mio | 0,52 % |

Le temps d’ouverture inclut la création du processus et l’attente du handle de fenêtre, avec sondage toutes les 100 ms. Le premier démarrage est lent sur cette machine. La mesure ne distingue pas la décompression des autres délais système. L’objectif de moins de 100 Mo reste dépassé pour la mémoire résidente totale. Les octets privés correspondent aux engagements privés du processus, une autre mesure. Le benchmark utilise WorkingSet64, PrivateMemorySize64 et TotalProcessorTime. Les moyennes CPU représentent respectivement 671,875 ms sur 12,019 s, 468,75 ms sur 12,010 s et 750 ms sur 12,016 s, divisées par 12 processeurs logiques.

## Tests réalisés

| Domaine | Résultat et portée |
| --- | --- |
| Solution et scripts | Compilation Release des quatre projets, zéro erreur et zéro avertissement. Publication par publish.ps1 et démarrage du fichier depuis dist. |
| Suite automatisée | 57 contrôles réussis. Comparaison numérique à quatre composantes, filtres de stabilité, origine HTTPS, collisions et évasions de chemins, ZIP, caches, parallélisme, préférences corrompues, Steam, signatures et annulation de processus. Voir [sortie brute](checks.txt). |
| Processus | Deuxième ouverture pendant que la première fenêtre fonctionnait. La seconde instance a quitté normalement et la première est restée en service. |
| Réseau | Obtention de v1.3.18.7 depuis l’API officielle, vérification des instructions du tag, du commit laf et de m124-08a5439a6b. Réponse de limitation réelle observée puis retour à la normale. |
| Téléchargements | Archives des sources, Skia Windows x64, Ninja 1.13.2 et CMake 4.5.2 téléchargées et vérifiées. Installateur Build Tools 2022 téléchargé, signature Microsoft vérifiée, installateur non exécuté. |
| Outils locaux | Détection avec vswhere de Visual Studio Build Tools 2022 17.14.47, MSVC 14.44.35207 x64, SDK Windows 10.0.26100.0, CMake et Ninja. |
| Aseprite 1.3.18.7 | Compilation du code officiel avec le moteur du lanceur, CMake 4.4.4 et Ninja. 1 562 tâches, phase Ninja de 4 min 49 s dans le premier essai réussi. Exécutable de 21 622 272 octets avant installation. |
| Aseprite 1.3.18.6 | Compilation officielle avec le CMake portable 4.5.2 et Ninja par la procédure manuelle sur les sources extraites par le moteur. Exécutable de 21 611 008 octets. |
| Détection et vérification | Contrôle du fichier Windows, de sa version, du dossier data, du thème, de icudtl.dat et de la sortie réelle de --version. Le suffixe -dev est celui des archives officielles compilées localement. |
| Installation et maintenance | Deux essais sur des racines isolées, avec le sous-dossier par défaut puis le chemin Édition pixélisée (test) & art\Aseprite. 191 fichiers contrôlés par installation à partir du premier dossier bin. Vérification du refus de désinstaller une copie externe. |
| Raccourcis | Création de deux fichiers .lnk par le composant Windows, contrôle puis retrait. Les dossiers de destination ont été redirigés vers un profil d’essai, sans modifier le Bureau réel. |
| Réparation | Suppression de icudtl.dat dans le dossier de test. Une anomalie détectée, restauration depuis les sorties conservées, contrôles d’intégrité et d’exécution réussis. |
| Mise à jour et restauration | Installation de 1.3.18.6, remplacement par 1.3.18.7, retour à 1.3.18.6 et déplacement vers un nouveau dossier accentué. Les versions ont été réellement compilées. |
| Échecs et annulation | Injection d’une panne en fin de copie, avant le contrôle final de la mise à jour. Retour à l’ancien manifeste et validation de chaque empreinte. Annulation en cours de transaction, arrêt d’un processus enfant dédié, reprise depuis un journal d’interruption préparé pour le test. |
| Désinstallation | Suppression de la copie gérée dans le périmètre d’essai. Conservation démontrée d’un projet ajouté et de fichiers modifiés. |
| Ouverture hors ligne | Échec HTTP injecté dans le test WPF, installation réelle, bouton Launch Aseprite actionné dans la fenêtre WPF. Fenêtre Aseprite v1.3.18.7-dev détectée et fermeture de la fenêtre SpriteForge observée. La copie de test utilisait son propre aseprite.ini. Le réseau Windows n’a pas été désactivé. |
| Interface | Ouverture du fichier livré et capture de sa fenêtre. Tests des boutons Settings, Install Aseprite jusqu’au récapitulatif puis annulation, Show Logs, Licenses, What’s New, cinq onglets de paramètres et vue de mise à jour. La vue de mise à jour a utilisé la réponse GitHub enregistrée avec le véritable exécutable 1.3.18.6. |
| Échelles | Captures du rendu WPF à 96, 120, 144 et 192 ppp, ainsi qu’à la taille minimale. Les réglages du bureau Windows sont restés inchangés. |
| Mise à jour du lanceur | Validation d’une signature de test, rejet d’un mauvais tag et d’un fichier altéré. Compilation de l’outil SignRelease. Contrôle de production désactivé, aucun dépôt créé. |

### Dernier essai du moteur

L’essai en deux temps depuis un cache vide a abouti avec CMake 4.5.2 portable téléchargé par le moteur. L’installation de la version 1.3.18.7 comptait 192 fichiers pour 23 269 881 octets. La copie du contrat EULA.txt à la racine s’ajoute aux 191 fichiers du dossier bin des essais précédents. La vérification de la version et des empreintes, la désinstallation et le nettoyage du dossier de compilation ont réussi.

### Incidents rencontrés

- Le dernier essai depuis un cache vide a été interrompu avec la session de travail après 1 267 tâches Ninja sur 1 562. La commande de test resume-test a recontrôlé l’archive de sources, le tag Skia et les instructions, puis réutilisé le dossier de compilation pour les 295 tâches restantes. Cette reprise incrémentale est propre au banc d’essai. Le lanceur propose après une interruption de reprendre l’installation à partir des archives validées et peut reconstruire les objets.
- Un premier téléchargement du SDK a été interrompu. Le second téléchargement complet a été vérifié avec le SHA-512 des métadonnées Microsoft.
- Le test MSVC lancé en bac à sable a échoué avec C1902. La compilation de 1.3.18.7 hors de cette isolation a abouti.
- La validation initiale d’un chemin de lecteur a refusé un répertoire légitime. Le contrôle a été corrigé puis vérifié sur deux installations complètes.
- Sur la version antérieure, plusieurs tentatives avec CMake 4.4.4 sont restées suspendues à la détection de sys/types.h. La cause exacte est indéterminée. La configuration avec 4.5.2 portable a abouti. Une option Build permet de demander cette variante et une absence de sortie de dix minutes interrompt désormais la configuration.
- Une vérification d’écran a atteint la limite de requêtes GitHub. Le programme a affiché l’heure de reprise. Après retour de GitHub, le parcours de vérification et d’annulation a réussi. Le moteur réutilise maintenant la réponse validée du démarrage pendant deux minutes pour le récapitulatif.

### Captures

[Accueil](captures/home-96.png) · [125 %](captures/home-120.png) · [150 %](captures/home-144.png) · [200 %](captures/home-192.png) · [Progression](captures/progress.png) · [Récapitulatif](captures/review.png) · [Journaux](captures/logs.png) · [Mise à jour](captures/update.png) · [Taille minimale](captures/update-small.png) · [Hors ligne](captures/offline.png) · [Limitation réelle](captures/rate-limit.png)

[General](captures/settings-0.png) · [Build](captures/settings-1.png) · [Storage](captures/settings-2.png) · [Maintenance](captures/settings-3.png) · [About](captures/settings-4.png)

## Limites de validation

Les fenêtres d’autorisation Microsoft, l’ajout de MSVC et du SDK sur une machine vierge, le redémarrage réel de Windows, le débranchement physique du réseau, Windows 10 et les changements de DPI entre plusieurs moniteurs n’ont pas été testés. Aucun client Steam personnel n’a été modifié. La lecture de bibliothèques Steam a été contrôlée sur un fichier VDF de test. Le test d’interruption utilise un journal préparé et une panne injectée, sans provoquer de coupure d’alimentation. La publication et la restauration automatique d’une mise à jour signée du lanceur restent à valider avec un éditeur réel.

## Reproduire les essais

Les tests ordinaires sont lancés par build.ps1. Les commandes ci-dessous s’exécutent à la racine du projet avec le SDK .NET 10 disponible dans le terminal. Réserver un dossier vide pour tous les essais d’intégration. Les essais de compilation nécessitent l’acceptation préalable de la licence Aseprite et des outils Microsoft déjà présents. Le mode install-stable télécharge les archives officielles, compile, vérifie et désinstalle la copie isolée. Il refuse de modifier Visual Studio.

~~~powershell
.\build.ps1
.\publish.ps1
dotnet run -c Release --project tests\SpriteForge.Tests -- bench dist\SpriteForge.exe
dotnet run -c Release --project tests\SpriteForge.Tests -- signature
dotnet run -c Release --project tests\SpriteForge.Tests -- network C:\SpriteForgeTests
dotnet run -c Release --project tests\SpriteForge.Tests -- install-stable C:\SpriteForgeTests
dotnet run -c Release --project tests\SpriteForge.VisualTests -- C:\SpriteForgeTests\Screens
~~~

Le mode versions prend une racine d’essai puis deux dossiers bin issus des compilations locales 1.3.18.6 et 1.3.18.7. Le mode launch du programme visuel prend un répertoire de captures puis le mot launch et un dossier bin complet. Il ouvre et ferme uniquement sa copie d’essai. Le mode resume-test attend le sous-dossier Run-… d’un précédent essai install-stable interrompu avant l’installation. Ne placez pas de projet personnel dans les répertoires réservés à ces tests.
