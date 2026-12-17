using Microsoft.AspNetCore.Mvc;
using System.Numerics;

namespace get_api.Controllers
{
    [ApiController]
    [Route("calc/kucheruk05work_gmail_com")]
    public class CalculatorContorller : ControllerBase
    {
        [HttpGet(Name = "")]
        public string Get(string x, string y)
        {           
            if(!BigInteger.TryParse(x, out BigInteger xn)||!BigInteger.TryParse(y, out BigInteger yn)||yn*xn==0)
            {
                return "NaN";
            }
            Console.WriteLine(xn%yn);
            return Calculator.NOK(xn,yn).ToString();
        }
    }
}
