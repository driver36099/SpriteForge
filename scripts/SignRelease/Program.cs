using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Use after final Authenticode signing. Never include a private key in the repository or release.
if (args.Length != 3 || !Regex.IsMatch(args[0], @"^v\d+\.\d+\.\d+$"))
{
    Console.Error.WriteLine("Usage: SignRelease vX.Y.Z path-to-SpriteForge.exe private-key.pem");
    return 2;
}

var file = Path.GetFullPath(args[1]);
var info = FileVersionInfo.GetVersionInfo(file);
var version = $"v{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}";
if (info.ProductName != "SpriteForge" || version != args[0])
    throw new InvalidDataException("This launcher does not match the requested release tag.");

using var key = RSA.Create();
key.ImportFromPem(File.ReadAllText(args[2]));
if (key.KeySize < 3072) throw new InvalidOperationException("Use an RSA key of at least 3072 bits.");
using var input = File.OpenRead(file);
var hash = Convert.ToHexString(SHA256.HashData(input));
var message = Encoding.UTF8.GetBytes(args[0] + "\n" + hash);
var signature = key.SignData(message, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
if (!key.VerifyData(message, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
    throw new CryptographicException("Signature verification failed.");
File.WriteAllBytes(file + ".sig", signature);
Console.WriteLine($"Wrote {file}.sig for SHA-256 {hash}");
return 0;
