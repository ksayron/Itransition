using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

internal static class CatalogueRandom
{
    public static int Count(decimal mean, ulong sample)
    {
        int integral = (int)decimal.Floor(mean);
        decimal threshold = mean - integral;
        decimal fraction = (decimal)sample / 18446744073709551616m;

        if (fraction < threshold)
            integral++;

        return integral;
    }

    public static ulong Key(string version, string locale, ulong seed, BigInteger coordinate,
        string domain, string id)
    {
        string[] parts =
        [
            version,
            locale,
            seed.ToString(CultureInfo.InvariantCulture),
            coordinate.ToString(CultureInfo.InvariantCulture),
            domain,
            id
        ];

        using var buffer = new MemoryStream();
        foreach (string part in parts)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(part);
            byte[] length = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);

            buffer.Write(length);
            buffer.Write(bytes);
        }

        byte[] hash = SHA256.HashData(buffer.ToArray());

        return BinaryPrimitives.ReadUInt64BigEndian(hash);
    }
}

