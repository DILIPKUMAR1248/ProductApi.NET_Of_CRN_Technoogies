using ProductApi.Application.DTOs;

namespace ProductApi.Application.Interfaces;

public interface IItemService
{
    Task<ItemDto> AddItemToProductAsync(int productId, CreateItemDto dto, CancellationToken cancellationToken = default);
    Task DeleteItemAsync(int itemId, CancellationToken cancellationToken = default);
}
