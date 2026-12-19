# SpriteForge 1.2.0 · Interface bilingue

La branche `main` contient les sources de la version 1.2.0. Le téléchargement public de SpriteForge 1.1.0 reste disponible séparément.

## Essayer la version 1.2.0

Avec le SDK .NET 10 x64 sous Windows, ouvrez PowerShell à la racine du dépôt. Pour générer le lanceur autonome et l’ouvrir, exécutez les deux commandes suivantes.

```powershell
.\publish.ps1
.\dist\SpriteForge.exe
```

[English est présélectionné](captures/1.2.0/language-en.png). Cliquez sur [Français](captures/1.2.0/language-fr.png) puis sur **Continuer**. Le choix reste modifiable dans **Paramètres → Général**. Vous pouvez essayer les réglages sans installer Aseprite.

| Rubrique | Contenu |
| --- | --- |
| Général | Langue du lanceur, animations, dossier, mises à jour d’Aseprite et raccourcis des copies gérées |
| Compilation | [Profils](captures/1.2.0/build-fr.png) et [options avancées](captures/1.2.0/advanced-fr.png) pour les tâches simultanées et CMake |
| Stockage | Espace occupé, nettoyage, emplacement du cache et fichiers à conserver |
| Aide | Actions adaptées à l’installation, restauration si disponible, diagnostic, licences et lien vers les versions du lanceur |

La langue de l’éditeur Aseprite est indépendante de celle du lanceur. Les notes des auteurs, les licences et les sorties des outils de compilation gardent leur langue d’origine.

## Contrôles sous Windows 11 x64

- Compilation et génération de l’exécutable autonome avec le SDK .NET 10, sans avertissement ni erreur.
- 83 contrôles hors ligne réussis, dont la correspondance des 331 entrées de traduction, les formats, la migration d’un ancien profil et la conservation des identifiants de compilation.
- 24 vérifications de l’interface WPF et 19 captures avec des paramètres de test isolés. Le scénario vérifie le premier démarrage, la fermeture avant confirmation, la sélection par défaut, le changement immédiat, la persistance après relance et les messages de diagnostic.
- Contrôle des réglages dans une fenêtre de 718 × 525. Le volet de compilation déplié tient en entier. Écran de langue également rendu à 144 ppp.
- Le scénario hors ligne utilise des données de test pour contrôler les écrans de mise à jour, les notes et la progression. Le récapitulatif est annulé avant installation. La compilation complète d’Aseprite n’a pas été relancée pour cette version du lanceur. Les [essais de compilation de la 1.1.0](TESTS.md) restent disponibles.

### Reproduire les contrôles

```powershell
.\build.ps1
dotnet run --no-build -c Release --project tests\SpriteForge.VisualTests -- "$env:TEMP\SpriteForge-UI" language
dotnet run --no-build -c Release --project tests\SpriteForge.Tests -- bench dist\SpriteForge.exe
```

Le dernier contrôle nécessite l’exécutable généré par `publish.ps1`. Fermez les autres instances du lanceur avant de l’exécuter.

### Mesure de l’exécutable local

La version autonome non signée pesait 61 980 483 octets (59,1 Mio). Sur le poste de test, la fenêtre est apparue en 2,16 s avec une nouvelle extraction du paquet. Sur l’écran de langue, le processus répondait et utilisait 111,6 Mio de mémoire résidente et 52,2 Mio de mémoire privée au moment de la mesure. La seconde instance s’est fermée normalement et la première a continué à répondre. Ces valeurs dépendent du poste et du cache local.
