using System.ComponentModel;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;


byte[] buffer = new byte[4096000];
List<byte[]> hashs =  new();

using(SHA3_256 sha = SHA3_256.Create())
{
    int count=0;
     foreach(var file in Directory.GetFiles(@"D:\Projects\Itransition_Course\task2\task2"))
    {
       using(FileStream fs = File.OpenRead(file))
        {
            int bytesread;
            while((bytesread = fs.Read(buffer, 0, buffer.Length)) > 0)
            {
                sha.TransformBlock(buffer, 0, bytesread,null,0);
            }
            sha.TransformFinalBlock(new byte[0],0,0);
            byte[] hashBytes=sha.Hash;
            hashs.Add(hashBytes);
        }
    }
}
    SortedDictionary<BigInteger,byte[]> pairs = new();
    foreach(var key in hashs)
    {
        BigInteger MulValue = 1;
        string hashString = BitConverter.ToString(key).Replace("-","");
        //string hashString = "63A6BA9E5DE66B11AD6C6D3D1B39A5456F65F918FDE6250565E365D89A5196C6";
        Console.WriteLine(hashString);
        //Console.WriteLine('1');
        foreach(char ch in hashString)
        {
            int mod = 1;
            if (Char.IsDigit(ch))
            {
                mod = (int)char.GetNumericValue(ch)+1;

            }
            else
            {
                
                mod = ch-'A'+11;
            }
            MulValue *= mod;
            //Console.WriteLine(ch+" "+mod+" "+MulValue);
        }
        pairs.Add(MulValue,key);
    }

    Console.WriteLine();
    string super = "";
    foreach (var item in pairs)
    {
        super += BitConverter.ToString(item.Value).Replace("-","").ToLower();
    }
    Console.WriteLine("\n"+super.Length);
    super += "kucheruk05work@gmail.com";
    Console.WriteLine(super);
    Console.WriteLine("\n"+super.Length);
using(SHA3_256 shaSuper = SHA3_256.Create())
{
    shaSuper.ComputeHash(Encoding.ASCII.GetBytes(super));
    Console.WriteLine(BitConverter.ToString(shaSuper.Hash).Replace("-","").ToLower());      
}