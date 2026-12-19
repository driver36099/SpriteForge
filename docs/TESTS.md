# Validation de SpriteForge 1.1.0

Essais du 19 décembre 2026 sous Windows 11 x64 avec 12 processeurs logiques, environ 32 Gio de RAM, MSVC 14.44.35207, SDK Windows 10.0.26100.0 et CMake 4.4.4. Le [rapport de la version 1.0.0](TESTS-1.0.0.md) conserve les essais antérieurs et leurs limites.

## Temps de configuration de CMake

**Gain mesuré de 79,4 secondes, soit 38,7 % du temps de configuration.** La comparaison utilise les mêmes archives vérifiées d’[Aseprite 1.3.18.7](https://github.com/aseprite/aseprite/releases/tag/v1.3.18.7) et de Skia m124-08a5439a6b déjà extraites, le même compilateur et un dossier de sortie vide pour chaque mesure. Les temps comprennent la génération des fichiers Ninja. Ils excluent l’initialisation de Visual Studio, les téléchargements, l’extraction et la compilation proprement dite.

| Essai | Durée | Résultat |
| --- | ---: | --- |
| Référence avec les options initiales | 205,2 s | Configuration de 203,4 s et génération de 1,7 s selon CMake |
| Essai intermédiaire | 158,6 s | Reprise de 19 résultats positifs. Les résultats négatifs vides étaient ignorés par load_cache. |
| Configuration optimisée | 125,8 s | Deux processus auxiliaires, 79 résultats repris au moment de configurer libarchive |
| Ninja après configuration optimisée | 4 min 33 s | 1 562 tâches terminées avec huit tâches parallèles autorisées |

Sur la dernière installation du poste, la configuration originale avait aussi pris environ 209 secondes. Le gain de 38,7 % correspond uniquement à la comparaison contrôlée des deux configurations. Il varie avec la machine et la charge. Il s’agit d’un essai par variante et le cache de fichiers de Windows n’a pas été vidé.

Les projets de test temporaires utilisent [CMAKE_TRY_COMPILE_CONFIGURATION](https://cmake.org/cmake/help/latest/variable/CMAKE_TRY_COMPILE_CONFIGURATION.html) avec Release. Le livrable Aseprite garde RelWithDebInfo. Sur les scripts vérifiés de libarchive, les processus auxiliaires lancent 87 tests indépendants avec les macros du projet et le même environnement MSVC. Ils travaillent en même temps que le projet principal. Le [point d’extension de CMake](https://cmake.org/cmake/help/latest/variable/CMAKE_PROJECT_PROJECT-NAME_INCLUDE.html) ne reprend que les résultats déjà terminés, pour les variables encore indéfinies. Les huit valeurs déjà connues du projet restent intactes. Aucun résultat de test ne provient d’une compilation précédente.

- Les 325 entrées HAVE_ internes de la configuration optimisée sont identiques à celles du témoin. Les sept en-têtes produits dans third_party ont les mêmes empreintes SHA-256, notamment ceux de curl et de libarchive.
- Le binaire issu de la compilation indique Aseprite 1.3.18.7-dev. Le lancement graphique de la copie isolée a ouvert la fenêtre d’Aseprite et fermé le lanceur. La copie a ensuite été désinstallée.
- Une limite d’une tâche, un projet libarchive inconnu ou un processus auxiliaire indisponible laissent les tests concernés à CMake. La case **Optimize CMake checks** désactive également le réglage Release lorsqu’elle est décochée.
- La mesure complète précède l’ajout de la vérification d’empreinte du fichier CheckFuncs_stub.c.in. L’essai final de l’interface a confirmé que les deux processus auxiliaires démarrent encore avec cette vérification.

## Notes de version et interface

Les deux pages de l’[API officielle GitHub](https://docs.github.com/en/rest/releases/releases#list-releases) ont fourni respectivement 20 et 15 versions stables après filtrage. Les essais ont vérifié le chargement automatique avant l’ouverture de la vue, la sélection d’une autre version, sa conservation pendant la pagination, puis la relecture des deux pages depuis le disque après une erreur HTTP injectée.

Pour contrôler l’offre de mise à jour sans toucher à l’installation personnelle, le test WPF a présenté la version précédente 1.3.18.6 dans son modèle d’affichage. Les fichiers installés dans le profil temporaire, les notes et les archives étaient réels. Le test a ouvert le récapitulatif, confirmé la préparation, consulté les notes pendant la configuration puis annulé CMake. Le contrôle de l’installation et la suppression du dossier de compilation ont réussi. L’écran de fin de mise à jour a été déclenché séparément avec la version réellement installée 1.3.18.7. Le parcours de remplacement complet entre deux versions distinctes a été testé en 1.0.0.

Une première capture a montré un bouton Update Now resté visible pendant la compilation. L’état des actions est maintenant recalculé même si la sélection de version reste identique. Un contrôle automatique vérifie le bouton Back to progress et l’absence de commande de lancement pendant la compilation.

[Accueil](captures/1.1.0/update-preview.png) · [Récapitulatif](captures/1.1.0/review-notes.png) · [Configuration](captures/1.1.0/configuring.png) · [Notes pendant la compilation](captures/1.1.0/releases-progress.png) · [Version précédente](captures/1.1.0/releases-older.png) · [Fin de mise à jour](captures/1.1.0/releases-installed.png) · [Hors ligne](captures/1.1.0/releases-offline.png) · [Réglages](captures/1.1.0/settings-1.png)

Rendus WPF à [100 %](captures/1.1.0/releases-96.png), [125 %](captures/1.1.0/releases-120.png), [150 %](captures/1.1.0/releases-144.png), [200 %](captures/1.1.0/releases-192.png) et [taille minimale](captures/1.1.0/releases-small.png). Les paramètres du bureau Windows sont restés inchangés.

## Exécutable livré

- **dist\SpriteForge.exe** en version 1.1.0, autonome Windows x64, 61 693 135 octets, soit 58,84 Mio. Publication par publish.ps1, zéro avertissement et zéro erreur. Les [73 contrôles automatisés](checks-1.1.0.txt) ont réussi.
- SHA-256 **B567DAC10948A1261E4A2E1321C6337DE769DE2BD6759A44BFA41B2C2A5C82E4**
- Un essai avec PATH réduit à System32 et DOTNET_ROOT retiré. Fenêtre détectée en 1,45 s, application réactive, deuxième instance refusée et fermeture normale.
- Au repos, 126,2 Mio de mémoire résidente, 58,3 Mio privés et environ 0,25 % du CPU total sur 12,013 s. La mesure porte uniquement sur le lanceur.
- Le fichier reste sans signature Authenticode. Les mises à jour du lanceur restent désactivées en l’absence de dépôt et de clé de production. Windows 10, un poste sans outils C++ et le débranchement physique du réseau n’ont pas été testés.

## Reproduire les essais

Les tests hors ligne sont lancés par build.ps1. Pour les deux essais de configuration, préparer deux répertoires isolés avec chacun les mêmes sources extraites dans src et Skia dans skia, sans dossier out préexistant. Les outils MSVC et le SDK doivent être installés. Les commandes suivantes utilisent le SDK .NET 10 depuis la racine du projet.

~~~powershell
.\build.ps1
dotnet run -c Release --project tests\SpriteForge.Tests -- configure-standard C:\SpriteForgeTests\Standard
dotnet run -c Release --project tests\SpriteForge.Tests -- configure C:\SpriteForgeTests\Optimized
.\publish.ps1
dotnet run -c Release --project tests\SpriteForge.Tests -- bench dist\SpriteForge.exe
~~~

Le mode notes du programme visuel accepte un dossier de captures, le mot notes, un dossier bin complet d’Aseprite compilé localement et, pour tester également l’annulation de CMake, un dossier de cache contenant les archives vérifiées de la version stable et de Skia. Le scénario de mise à jour a été conçu pour les versions 1.3.18.6 et 1.3.18.7.
