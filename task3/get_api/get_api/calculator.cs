using System.Numerics;

namespace get_api
{
    public static class Calculator
    {
        public static BigInteger NOK(BigInteger x, BigInteger y)
        {
            Console.WriteLine(x+" "+y);
            return x*y/NOD(BigInteger.Max(x,y),BigInteger.Min(x,y));
        }
        static BigInteger NOD(BigInteger x, BigInteger y)
        {
            if(x==0||y==0){return BigInteger.Max(x,y);}
            if(x==1||y==1){return 1;}
            if(x%y ==0)
                return y;
            else
                return NOD(y,x%y);
            
        }
    }
}
