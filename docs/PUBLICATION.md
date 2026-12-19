# Publier SpriteForge

La mise à jour du lanceur est désactivée dans cette livraison. Le code se trouve dans **src/SpriteForge.Core/LauncherUpdateService.cs**. Les mises à jour d’Aseprite restent indépendantes de ce réglage.

## Créer une version autonome

1. Installer un SDK .NET 10 x64 sur Windows. Pour utiliser l’IDE, ouvrir SpriteForge.sln avec une version de Visual Studio compatible avec .NET 10 et la charge de travail .NET Desktop.
2. Modifier la propriété Version de Directory.Build.props, par exemple 1.0.1. Utiliser trois composantes numériques, sans suffixe.
3. Depuis la racine du projet, exécuter .\publish.ps1. Le script reconstruit la solution, lance les contrôles hors ligne puis publie pour win-x64. Vérifier dist\SpriteForge.exe par double-clic dans un compte Windows de test, y compris sans SDK.
4. Signer le fichier avec le certificat Authenticode de l’éditeur si disponible. Effectuer cette opération **avant** de calculer son empreinte et la signature détachée.
5. Conserver le SHA-256 calculé par Get-FileHash sur le fichier définitif. Distribuer exclusivement le lanceur, ses notices et éventuellement ses propres sources. Exclure les dossiers de test, les téléchargements, les clés privées et chaque fichier produit par la compilation d’Aseprite.

## Activer la vérification des mises à jour du lanceur

1. Créer le véritable dépôt public de l’éditeur. Dans LauncherUpdateService.cs, définir Repository avec uniquement le propriétaire et le nom du dépôt séparés par une barre oblique.
2. Préparer une paire de clés RSA de signature de 3072 bits au minimum dans un environnement de publication sécurisé. Conserver la clé privée hors du projet, hors des artefacts et hors du poste d’un utilisateur. Placer la partie publique SPKI au format PEM, délimitée par BEGIN PUBLIC KEY et END PUBLIC KEY, dans PublicKeyPem. Une chaîne brute multiligne C# convient. La clé publique doit être identique à celle correspondant à la clé de signature.
3. Publier une première version avec ces deux paramètres. La distribuer manuellement par un canal authentifié. Une version antérieure dépourvue de clé ne pourra pas amorcer cette confiance à distance.
4. Pour chaque version suivante, terminer la compilation et la signature Authenticode, puis générer la signature détachée. Le programme SignRelease accepte un fichier de clé privée PEM accessible uniquement au compte de publication. Pour une clé protégée matériellement, faire signer le même message par le service de signature de l’éditeur.

~~~powershell
dotnet run --project scripts\SignRelease -c Release -- v1.0.1 dist\SpriteForge.exe $env:SPRITEFORGE_PRIVATE_KEY_PATH
Get-FileHash -LiteralPath .\dist\SpriteForge.exe -Algorithm SHA256
~~~

5. Créer une GitHub Release stable portant exactement le même tag vX.Y.Z. Ajouter les notes et les deux fichiers nommés **SpriteForge.exe** et **SpriteForge.exe.sig**. Ne jamais modifier le binaire après signature.
6. Dans Settings → About → Check for SpriteForge updates, vérifier la détection depuis une version plus ancienne, puis la substitution, le redémarrage et la conservation des paramètres. Tester aussi le refus d’une signature incorrecte, un fichier indisponible et un échec au démarrage avant de généraliser la diffusion. Ces essais de publication nécessitent le dépôt et la clé réels.

## Protocole et récupération

La signature est une suite d’octets binaires RSA PKCS#1 v1.5 avec SHA-256, calculée sur la représentation UTF-8 du tag, d’un saut de ligne LF et du SHA-256 du binaire en hexadécimal majuscule, sans retour final. Les empreintes de téléchargement fournies par GitHub sont contrôlées lorsqu’elles existent. La signature détachée est obligatoire.

L’utilisateur déclenche le contrôle et confirme le remplacement. Une copie temporaire vérifiée attend la sortie de l’ancienne instance. Elle place le nouveau fichier sur le même volume que la cible, contrôle sa copie et utilise File.Replace avec une sauvegarde. La nouvelle instance signale le premier rendu. Si ce signal manque, le processus temporaire tente de restaurer la sauvegarde et de relancer l’ancienne version. Le dossier du lanceur doit être accessible en écriture. Conserver le nom SpriteForge.exe. Les paramètres restent dans le profil Windows.

Une rotation de clé nécessite de déployer avec l’ancienne clé une version intermédiaire contenant la nouvelle clé publique. En cas de perte de confiance dans la clé de publication, privilégier une nouvelle distribution manuelle authentifiée.

## Prendre en charge une nouvelle procédure Aseprite

Pour activer les tests parallèles sur une nouvelle révision de libarchive, examiner le bloc de détection des fonctions, ses macros et les options MSVC. Comparer les résultats des deux configurations dans des dossiers vides, y compris les en-têtes générés, avant d’ajuster les empreintes et le nombre de tests attendus dans ParallelProbes.cs. Une révision inconnue conserve les vérifications séquentielles.

Vérifier INSTALL.md du tag, sa licence, le SHA du sous-module laf et son fichier misc/skia-tag.txt. Comparer les instructions Windows et l’archive officielle à celles de la version déjà prise en charge. Actualiser GitHubReleaseService.Resolve, ValidateInstructions, ToolDetection, les composants Microsoft et les options CMake ensemble si nécessaire. Pour un paquet historique sans digest GitHub, consigner une empreinte vérifiée pour la révision précise. Tester installation, mise à jour, sauvegarde et restauration sur un profil isolé avant diffusion.
