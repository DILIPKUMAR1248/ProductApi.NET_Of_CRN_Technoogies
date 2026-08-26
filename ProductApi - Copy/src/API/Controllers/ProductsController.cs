using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;

namespace ProductApi.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/products")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IItemService _itemService;
    private readonly ICurrentUserService _currentUserService;

    public ProductsController(IProductService productService, IItemService itemService, ICurrentUserService currentUserService)
    {
        _productService = productService;
        _itemService = itemService;
        _currentUserService = currentUserService;
    }

    /// <summary>Get a paged list of products, optionally filtered by name.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetAllAsync(pageNumber, pageSize, search, cancellationToken);
        return Ok(result);
    }

    /// <summary>Get a single product by id.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _productService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>Create a new product.</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto, CancellationToken cancellationToken)
    {
        var result = await _productService.CreateAsync(dto, _currentUserService.UserName, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id, version = "1.0" }, result);
    }

    /// <summary>Update an existing product.</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] UpdateProductDto dto, CancellationToken cancellationToken)
    {
        var result = await _productService.UpdateAsync(id, dto, _currentUserService.UserName, cancellationToken);
        return Ok(result);
    }

    /// <summary>Delete a product.</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Get related items (inventory quantities) for a product.</summary>
    [HttpGet("{id:int}/items")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<ItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ItemDto>>> GetItems(int id, CancellationToken cancellationToken)
    {
        var result = await _productService.GetItemsForProductAsync(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>Add an item (inventory record) to a product.</summary>
    [HttpPost("{id:int}/items")]
    [Authorize]
    [ProducesResponseType(typeof(ItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemDto>> AddItem(int id, [FromBody] CreateItemDto dto, CancellationToken cancellationToken)
    {
        var result = await _itemService.AddItemToProductAsync(id, dto, cancellationToken);
        return CreatedAtAction(nameof(GetItems), new { id, version = "1.0" }, result);
    }

    /// <summary>Delete an item (inventory record) belonging to a product.</summary>
    [HttpDelete("items/{itemId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(int itemId, CancellationToken cancellationToken)
    {
        await _itemService.DeleteItemAsync(itemId, cancellationToken);
        return NoContent();
    }
}
