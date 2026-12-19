# Publier SpriteForge

La mise à jour du lanceur utilise les [versions officielles de driver36099/SpriteForge](https://github.com/driver36099/SpriteForge/releases). Elle reste indépendante des mises à jour d’Aseprite.

## Préparer une release

1. Vérifiez la propriété `Version` dans `Directory.Build.props`. Le tag GitHub doit correspondre exactement à cette valeur précédée de `v`, par exemple `v1.3.0`.
2. Depuis PowerShell, à la racine du dépôt, exécutez `.\publish.ps1 -RequireUpdateSignature` avec le SDK .NET 10 x64 et le compte Windows qui détient la clé de publication. Le script lance les contrôles, crée le programme autonome et vérifie la signature de mise à jour. Pour une compilation locale sans clé, utilisez `.\publish.ps1`.
3. Essayez le nouveau fichier sur Windows. Vérifiez que le SHA-256 du fichier final correspond à celui annoncé par le script. Conservez sa signature associée.
4. Dans [Create a new release](https://github.com/driver36099/SpriteForge/releases/new), choisissez le commit correspondant aux sources testées, créez le tag et ajoutez les notes de version. Joignez **les deux fichiers générés ensemble**, `dist\SpriteForge.exe` et `dist\SpriteForge.exe.sig`. Utilisez leurs noms exacts. Publiez une version stable en tant que dernière version. Les utilisateurs téléchargent seulement l’exécutable pour la première installation.
5. Le lanceur 1.2.0 n’intègre aucune clé de mise à jour. Ses utilisateurs doivent récupérer manuellement le premier exécutable configuré pour les mises à jour. Pour les versions suivantes, vérifiez la détection depuis une copie antérieure dotée de la même clé.

Ne joignez ni clé privée, ni dossier de travail, ni fichiers d’Aseprite. Si vous modifiez le binaire après signature, recommencez la publication locale avant de déposer les deux fichiers.

## Clé privée du projet

Le programme de publication utilise la clé de signature RSA 3072 bits nommée `SpriteForge.driver36099.Release.1` dans le fournisseur de stockage Windows du compte de publication. Le dépôt ne contient que la clé publique `src/SpriteForge.Core/Publisher.pub` quand elle a été initialisée. Le lanceur lit cette clé dans ses ressources compilées. Il ne fait jamais confiance à une clé fournie par le téléchargement.

Pour un nouveau projet sans clé, seul le responsable de publication doit réaliser cette initialisation une fois. Le programme refuse d’écraser un fichier existant.

```powershell
.\publish.ps1 -InitializeUpdateKey
```

Cette commande crée la clé dans le profil Windows, écrit la partie publique dans `src/SpriteForge.Core/Publisher.pub`, puis compile et signe le lanceur. Ajoutez uniquement le fichier public aux sources sur GitHub avant de créer le tag. Pour chaque version suivante, utilisez `.\publish.ps1 -RequireUpdateSignature`.

Conservez le profil de publication et une sauvegarde chiffrée et sécurisée de la clé. Un autre compte peut compiler le logiciel, mais ne peut pas produire de mise à jour acceptée par les versions qui font confiance à cette clé. Une rotation normale nécessite de signer une version intermédiaire avec l’ancienne clé. En cas de perte de la clé, la nouvelle chaîne de confiance nécessite une distribution manuelle vérifiée.

## Signature Windows et avertissements

La signature détachée protège les mises à jour de SpriteForge. Pour afficher un éditeur vérifié dans Windows, il faut aussi un certificat de signature de code approuvé. Si vous en possédez un dans le magasin personnel de votre compte Windows, le script prend en charge [SignTool du SDK Windows](https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool). Indiquez l’empreinte de votre certificat et l’URL d’horodatage RFC 3161 fournie par votre prestataire.

```powershell
.\publish.ps1 -RequireUpdateSignature -CertificateThumbprint $env:SPRITEFORGE_CERT_THUMBPRINT -TimestampUrl $env:SPRITEFORGE_TIMESTAMP_URL
Get-AuthenticodeSignature -LiteralPath .\dist\SpriteForge.exe
Get-FileHash -LiteralPath .\dist\SpriteForge.exe -Algorithm SHA256
```

Le script signe et vérifie le binaire avec Authenticode avant de produire le fichier `.sig`. Une nouvelle version peut encore déclencher une alerte de [réputation SmartScreen](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation). Si Defender détecte une menace, suspendez la diffusion du fichier concerné, vérifiez son origine et soumettez le fichier exact au [portail d’analyse de Microsoft](https://www.microsoft.com/en-us/wdsi/filesubmission) en choisissant **Software developer**. Pour une alerte provenant d’Avast, utilisez le [formulaire de révision d’Avast](https://support.avast.com/fr-ch/article/submit-file-url) avec le nom de la détection et son identifiant. Laissez les protections Windows actives.

## Fonctionnement et récupération

Le contrôle au démarrage recherche une version stable plus récente sur GitHub. Sans clé de publication, seule l’annonce est active. Un clic affiche les notes et permet d’ouvrir la page GitHub. Une version dotée de la clé demande confirmation avant l’installation. Le redémarrage automatique peut être activé dans **Paramètres → Aide → À propos de SpriteForge**. Une réponse reçue pendant une compilation reste disponible dans la barre du haut.

Le lanceur vérifie les noms et adresses des fichiers, leurs tailles et les empreintes fournies par GitHub. La signature RSA PKCS#1 v1.5 avec SHA-256 couvre le tag, un saut de ligne LF et le SHA-256 du binaire en hexadécimal majuscule, encodés en UTF-8. Le programme vérifie aussi le produit et sa version. Le fichier doit s’appeler `SpriteForge.exe` et se trouver dans un dossier accessible en écriture.

La copie temporaire vérifiée attend la fermeture de l’ancienne instance. Elle vérifie la copie sur le volume cible, remplace le binaire avec sauvegarde et attend le premier rendu du nouveau lanceur. Si le redémarrage échoue, elle tente de restaurer l’exécutable précédent. Les paramètres restent dans le profil Windows.

## Prendre en charge une nouvelle procédure Aseprite

Pour activer les tests parallèles sur une nouvelle révision de libarchive, examiner le bloc de détection des fonctions, ses macros et les options MSVC. Comparer les résultats des deux configurations dans des dossiers vides, y compris les en-têtes générés, avant d’ajuster les empreintes et le nombre de tests attendus dans ParallelProbes.cs. Une révision inconnue conserve les vérifications séquentielles.

Vérifier INSTALL.md du tag, sa licence, le SHA du sous-module laf et son fichier misc/skia-tag.txt. Comparer les instructions Windows et l’archive officielle à celles de la version déjà prise en charge. Actualiser GitHubReleaseService.Resolve, ValidateInstructions, ToolDetection, les composants Microsoft et les options CMake ensemble si nécessaire. Pour un paquet historique sans digest GitHub, consigner une empreinte vérifiée pour la révision précise. Tester installation, mise à jour, sauvegarde et restauration sur un profil isolé avant diffusion.
