using Microsoft.AspNetCore.Mvc;

namespace APIdemo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private static readonly List<Product> products =
        [
            new Product(1, "iPhone 15", 20000000),
            new Product(2, "Samsung S24", 18000000),
            new Product(3, "Laptop Dell", 15000000)
        ];

        [HttpGet]
        public IActionResult GetProducts() => Ok(products);

        [HttpGet("{id:int}")]
        public IActionResult GetProduct(int id) => products.FirstOrDefault(product => product.Id == id) is { } product ? Ok(product) : NotFound();

        [HttpPost]
        public IActionResult CreateProduct(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0) return BadRequest("Tên và giá sản phẩm không hợp lệ.");
            var created = product with { Id = products.Count == 0 ? 1 : products.Max(item => item.Id) + 1 };
            products.Add(created);
            return CreatedAtAction(nameof(GetProduct), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public IActionResult UpdateProduct(int id, Product product)
        {
            var index = products.FindIndex(item => item.Id == id);
            if (index < 0) return NotFound();
            if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0) return BadRequest("Tên và giá sản phẩm không hợp lệ.");
            products[index] = product with { Id = id };
            return Ok(products[index]);
        }

        [HttpDelete("{id:int}")]
        public IActionResult DeleteProduct(int id) => products.RemoveAll(product => product.Id == id) == 0 ? NotFound() : NoContent();

        public record Product(int Id, string Name, decimal Price);
    }
}