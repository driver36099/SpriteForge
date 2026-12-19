using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Publisher tool, never shipped with SpriteForge. The private key stays in the
// publisher's Windows profile. Only the public key belongs in source control.
const string KeyName = "SpriteForge.driver36099.Release.1";
var provider = CngProvider.MicrosoftSoftwareKeyStorageProvider;
if (args is ["init", string destination])
{
    string publicPath = Path.GetFullPath(destination);
    if (!Path.GetFileName(publicPath).Equals("Publisher.pub", StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("Expected Publisher.pub");
    if (File.Exists(publicPath)) throw new IOException("An update key is already pinned. Refusing to replace it.");
    using var signingKey = CngKey.Exists(KeyName, provider) ? CngKey.Open(KeyName, provider) :
        CngKey.Create(CngAlgorithm.Rsa, KeyName, new CngKeyCreationParameters
        {
            Provider = provider,
            KeyUsage = CngKeyUsages.Signing,
            ExportPolicy = CngExportPolicies.AllowExport, // encrypted export only
            Parameters = { new CngProperty("Length", BitConverter.GetBytes(3072), CngPropertyOptions.None) }
        });
    using var signer = new RSACng(signingKey);
    if (signer.KeySize < 3072) throw new CryptographicException("Expected at least 3072 bits.");
    using var output = new FileStream(publicPath, FileMode.CreateNew, FileAccess.Write);
    output.Write(Encoding.ASCII.GetBytes(signer.ExportSubjectPublicKeyInfoPem() + "\n"));
    Console.WriteLine("Public update key written to " + publicPath);
    return 0;
}

if (args.Length != 3 || !Regex.IsMatch(args[0], @"\Av\d+\.\d+\.\d+\z"))
{
    Console.Error.WriteLine("Usage: SignRelease init Publisher.pub | SignRelease vX.Y.Z SpriteForge.exe Publisher.pub");
    return 2;
}

var file = Path.GetFullPath(args[1]);
var info = FileVersionInfo.GetVersionInfo(file);
var version = $"v{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}";
if (info.ProductName != "SpriteForge" || version != args[0])
    throw new InvalidDataException("This launcher does not match the requested release tag.");

using var key = CngKey.Open(KeyName, provider);
using var rsa = new RSACng(key);
using var trusted = RSA.Create();
trusted.ImportFromPem(File.ReadAllText(args[2]));
if (rsa.KeySize < 3072 || !trusted.ExportSubjectPublicKeyInfo().SequenceEqual(rsa.ExportSubjectPublicKeyInfo()))
    throw new CryptographicException("This Windows account does not hold the pinned publishing key.");
using var input = File.OpenRead(file);
var hash = Convert.ToHexString(SHA256.HashData(input));
var message = Encoding.UTF8.GetBytes(args[0] + "\n" + hash);
var signature = rsa.SignData(message, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
if (!trusted.VerifyData(message, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
    throw new CryptographicException("Signature verification failed.");
File.WriteAllBytes(file + ".sig", signature);
Console.WriteLine($"Verified {Path.GetFileName(file)}.sig for {version} (SHA-256 {hash})");
return 0;
