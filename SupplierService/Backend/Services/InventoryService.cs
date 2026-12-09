using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using SupplierService.Data;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Models;

namespace SupplierService.Services;

public class InventoryService : IInventoryService
{
    private readonly SupplierDbContext _context;

    public InventoryService(SupplierDbContext context)
    {
        _context = context;
    }

    public async Task<List<InventoryDto>> GetSupplierItemsAsync(int supplierId)
    {
        return await _context
            .InventoryItems.AsNoTracking()
            .Where(i => i.SupplierId == supplierId)
            .OrderBy(i => i.ProductName)
            .Select(i => new InventoryDto
            {
                Id = i.Id,
                ProductName = i.ProductName,
                Category = i.Category,
                Quantity = i.Quantity,
                Unit = i.Unit,
                UnitPrice = i.UnitPrice,
            })
            .ToListAsync();
    }

    public async Task<IdResponseDto> CreateItemAsync(CreateInventoryDto dto, UserDto supplier)
    {
        string product = Rules.Text(dto.ProductName, 100, "Stock item");
        string category = string.IsNullOrWhiteSpace(dto.Category) ? "General" : Rules.Text(dto.Category, 50, "Category");
        string unit = Rules.Unit(dto.Unit);
        Rules.Quantity(dto.Quantity);
        Rules.Price(dto.UnitPrice);
        if (
            await _context.InventoryItems.AnyAsync(i =>
                i.SupplierId == supplier.Id
                && i.ProductName.ToLower() == product.ToLower()
                && i.Unit == unit
            )
        )
            throw Problem.Conflict("Edit the existing inventory line instead.");
        await _context.EnsureProfileAsync(supplier);
        var item = new InventoryItem
        {
            SupplierId = supplier.Id,
            ProductName = product,
            Category = category,
            Unit = unit,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
        };
        _context.InventoryItems.Add(item);
        await _context.SaveChangesAsync();
        return new IdResponseDto { Id = item.Id };
    }

    public async Task<bool> UpdateItemAsync(int id, UpdateInventoryDto dto, int supplierId)
    {
        Rules.Need(dto.Quantity is >= 0 and <= 1000000, "Stock must be 0 to 1,000,000.");
        Rules.Price(dto.UnitPrice);
        var item = await _context.InventoryItems.SingleOrDefaultAsync(i =>
            i.Id == id && i.SupplierId == supplierId
        );
        if (item == null)
            return false;
        // Existing quotations keep their agreed price when inventory prices change.
        if (!string.IsNullOrWhiteSpace(dto.Category))
            item.Category = Rules.Text(dto.Category, 50, "Category");
        item.Quantity = dto.Quantity;
        item.UnitPrice = dto.UnitPrice;
        item.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteItemAsync(int id, int supplierId)
    {
        var item = await _context.InventoryItems.SingleOrDefaultAsync(i =>
            i.Id == id && i.SupplierId == supplierId
        );
        if (item == null)
            return false;

        if (await _context.Quotations.AnyAsync(q => q.InventoryItemId == id))
            throw Problem.Conflict(
                "This stock item has existing quotations and cannot be deleted. Set its quantity to 0 instead."
            );

        _context.InventoryItems.Remove(item);
        await _context.SaveChangesAsync();
        return true;
    }
}
