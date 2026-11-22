using System.Security.Cryptography;
using System.Text;

namespace TlsSimulation.Crypto;

public static class TlsPrf
{
    public static byte[] Derive(ReadOnlySpan<byte> secret, string label, ReadOnlySpan<byte> seed, int length)
    {
        byte[] labelAndSeed = [.. Encoding.ASCII.GetBytes(label), .. seed];
        var output = new byte[length];
        var chain = labelAndSeed;
        var offset = 0;

        while (offset < length)
        {
            chain = HMACSHA256.HashData(secret, chain);
            byte[] blockInput = [.. chain, .. labelAndSeed];
            var block = HMACSHA256.HashData(secret, blockInput);
            var count = Math.Min(block.Length, length - offset);
            block.AsSpan(0, count).CopyTo(output.AsSpan(offset));
            offset += count;
        }

        return output;
    }
}
