using GeorgiaTechLibrary.Models;
using GeorgiaTechLibrary.Workers;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace GeorgiaTechLibrary.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CartController  : ControllerBase
{
    [HttpPost]
    public IActionResult Post([FromBody] ShoppingCart cart)
    {
        
        if (cart == null)
            return BadRequest("An error occured, please contact support");

        var worker = new OrderWorker();
        
        worker.HandleShoppingCart(cart);

        return Ok(new
        {
            received = true
        });
    }
}