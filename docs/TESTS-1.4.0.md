# Validation de SpriteForge 1.4.0

## Jeux et interface

Sous Windows x64, avec le SDK .NET 10 installé, ouvrez PowerShell à la racine du dépôt. Les commandes suivantes compilent la solution, exécutent les contrôles du moteur puis capturent l’interface dans un dossier de test.

```powershell
.\build.ps1 -Configuration Release
$captures = Join-Path $env:TEMP ("SpriteForge-tests-" + [guid]::NewGuid().ToString("N"))
dotnet run --no-build --project tests\SpriteForge.VisualTests -c Release -- "$captures\game" game
dotnet run --no-build --project tests\SpriteForge.VisualTests -c Release -- "$captures\language" language
```

| Série | Résultats |
| --- | --- |
| Moteur | 121 contrôles réussis, dont les collisions de Snake, les drapeaux et les cases voisines du Démineur, les signatures et la restauration après échec. |
| Jeux et mise à jour | 55 contrôles WPF réussis, dont le changement de jeu, la reprise, l’arrêt des minuteurs, les nouveautés, l’annulation et la vérification finale. |
| Langues et paramètres | 24 contrôles WPF réussis, dont la persistance du choix, la traduction des réglages et la taille minimale de fenêtre. |

- **[Sélection des jeux](captures/1.4.0/menu-fr.png)**. Les trois jeux sont facultatifs. Les essais utilisent les fenêtres WPF du lanceur avec un profil isolé, des réponses GitHub simulées et une progression de compilation simulée. La validation de cette version n’a pas relancé une compilation complète d’Aseprite.
- **[Snake](captures/1.4.0/snake-fr.png)**. Les essais vérifient les changements de direction, le refus d’un demi-tour, la croissance, l’accélération, les obstacles et la conservation du record. Un parcours couvrant chaque case remplit le plateau et déclenche la victoire.
- **[Démineur](captures/1.4.0/mines-fr.png)**. Les 112 positions de départ sont vérifiées. La première case et ses voisines sont sûres. Les essais recomptent les mines voisines indépendamment, posent et retirent des drapeaux et vérifient la victoire et la défaite.

## Mise à jour locale depuis la 1.3.0

L’essai a utilisé une copie de l’exécutable correspondant à l’empreinte de la [release 1.3.0](https://github.com/driver36099/SpriteForge/releases/tag/v1.3.0) et la version 1.4.0 compilée avec la même clé de publication.

1. Le moteur extrait de la version 1.3.0 a reconnu les métadonnées prévues pour la nouvelle version. Il a validé la signature réelle pour `v1.4.0` et rejeté cette signature avec un autre tag.
2. Les deux fichiers de la nouvelle version ont été fournis localement au programme de mise à jour. Celui-ci a remplacé la copie de test et reçu la confirmation du premier affichage de la nouvelle fenêtre. Le nouveau processus s’est fermé normalement.
3. L’empreinte après remplacement correspondait au binaire signé. Le moteur et les ressources françaises extraits du fichier autonome correspondaient aux versions testées.

La signature de mise à jour protège le téléchargement du lanceur. La signature Windows Authenticode est indépendante. Voir le [guide de publication](PUBLICATION.md).

## Essai à effectuer après publication

La détection et le téléchargement de la nouvelle release publique demandent que GitHub la présente comme dernière version stable. Le tag doit être `v1.4.0`, avec les deux fichiers `SpriteForge.exe` et `SpriteForge.exe.sig` issus de la même publication locale.

1. Fermez toute instance du lanceur puis ouvrez une copie de la version 1.3.0 dans un dossier accessible en écriture. Conservez le nom `SpriteForge.exe`.
2. Au besoin, ouvrez **Paramètres → Aide → À propos de SpriteForge → Vérifier les mises à jour de SpriteForge**.
3. Vérifiez les notes et choisissez **Installer et redémarrer** si le redémarrage automatique est désactivé.
4. Après le redémarrage, vérifiez la version **1.4.0** dans le pied de fenêtre et la conservation des préférences.
