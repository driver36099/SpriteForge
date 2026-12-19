# Vérifier SpriteForge 1.3.0

## Reproduire les essais

Sous Windows x64, ouvrez PowerShell à la racine du dépôt avec le SDK .NET 10. La première publication nécessite une connexion pour récupérer les composants du SDK. La commande de publication crée `dist\SpriteForge.exe` et exécute les tests du moteur.

```powershell
.\publish.ps1
$captures = Join-Path $env:TEMP ("SpriteForge-tests-" + [guid]::NewGuid().ToString("N"))
dotnet run --no-build --project tests\SpriteForge.VisualTests -c Release -- "$captures\game" game
dotnet run --no-build --project tests\SpriteForge.VisualTests -c Release -- "$captures\language" language
```

Les scénarios WPF utilisent un profil temporaire. Ils ouvrent de vraies fenêtres hors écran avec une progression et des réponses GitHub simulées. Les captures se trouvent dans le dossier `$captures`.

## Résultats

| Contrôles | Résultat observé |
| --- | --- |
| Moteur et stockage | 102 contrôles réussis, dont la récupération après échec, les collisions, les signatures et le remplacement de fichiers de test. |
| Jeu et mise à jour du lanceur | 29 contrôles WPF réussis dans chaque configuration testée, avec et sans clé publique intégrée. |
| Langues et paramètres | 24 contrôles WPF réussis, dont le changement de langue, la persistance des préférences et la taille minimale de fenêtre. |
| Publication Windows x64 | Le lanceur autonome s’ouvre, reste réactif et se ferme normalement. Le second démarrage conserve l’instance active. Les ressources françaises extraites correspondent à celles testées. |

### Braise express

- L’[invitation](captures/1.3.0/invite-fr.png) apparaît après confirmation de la compilation. Le jeu reste déchargé tant que personne ne clique sur **Jouer**.
- Une simulation de dix minutes vérifie les sauts, l’augmentation de la vitesse, le ramassage des étoiles et le score. Les collisions terminent uniquement la partie. Le record reste disponible pendant la même compilation.
- En [pleine partie](captures/1.3.0/game-fr.png), la progression continue et **Annuler** reste disponible. La pause arrête le minuteur. La lecture des notes, le retour au suivi, la reprise, une nouvelle partie et le passage à la vérification finale sont contrôlés en français et en anglais.

### Mises à jour du lanceur

- Le contrôle automatique peut être désactivé. Une réponse arrivée en cours de compilation ne l’interrompt pas. Les essais vérifient l’affichage des notes, le report et la réouverture de la proposition.
- Sans clé publique, l’action proposée ouvre la publication GitHub. Une copie de test distincte avec une clé publique temporaire a permis de vérifier l’affichage de **Installer et redémarrer**. La clé de test est exclue des sources et de l’exécutable distribué.
- Les contrôles rejettent notamment les brouillons, les préversions, les versions antérieures, les fichiers en double, une source inattendue, un tag différent et un fichier modifié. Un échec de démarrage simulé restaure le contenu initial.

## Vérifications avant diffusion

Les essais de cette version ne couvrent ni une nouvelle compilation complète d’Aseprite ni le téléchargement et le redémarrage depuis une future release publique signée. Pour cette dernière vérification, utilisez deux versions successives configurées avec la même clé et suivez le [guide de publication](PUBLICATION.md). Vérifiez également l’éditeur affiché par Windows et toute alerte de sécurité sur le fichier exact à distribuer.
