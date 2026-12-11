using AgriConnect.Contracts.DTOs;
using AgriConnect.Contracts.Enums;
using AgriConnect.Hosting;
using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class CropListingService : ICropListingService
{
    private readonly FarmerDbContext _context;

    public CropListingService(FarmerDbContext context)
    {
        _context = context;
    }

    public async Task<List<CropListingDto>> GetListingsAsync(int? farmerId = null, bool includeUnavailable = false)
    {
        // Public marketplace shows available harvests only; owners, admins, and officers can see all statuses.
        return await _context
            .CropListings.AsNoTracking()
            .Where(c => farmerId == null ? (includeUnavailable || c.IsAvailable) : c.FarmerId == farmerId)
            .OrderByDescending(c => c.Id)
            .Select(c => new CropListingDto
            {
                Id = c.Id,
                CropName = c.CropName,
                Quantity = c.Quantity,
                Unit = c.Unit,
                PricePerUnit = c.PricePerUnit,
                HarvestDate = c.HarvestDate,
                IsAvailable = c.IsAvailable,
                Description = c.Description ?? "",
                FarmerName = c.Farmer.FullName,
                District = c.Farmer.Location,
                Phone = c.Farmer.Phone,
                ImageData = c.ImageData,
            })
            .ToListAsync();
    }

    public async Task<IdResponseDto> CreateListingAsync(CreateCropListingDto dto, UserDto farmer)
    {
        Rules.Need(
            dto.Quantity is > 0 and <= 1000000 && decimal.Round(dto.Quantity, 2) == dto.Quantity,
            "Enter a positive quantity with up to two decimals."
        );
        Rules.Price(dto.PricePerUnit);
        Rules.Need(
            dto.HarvestDate.Year >= 2000 && dto.HarvestDate.Date <= Rules.Today,
            "Use an actual harvest date, not a future date."
        );
        var description = (dto.Description ?? "").Trim();
        Rules.Need(description.Length <= 500, "Description cannot exceed 500 characters.");
        await _context.EnsureProfileAsync(farmer);
        var crop = new CropListing
        {
            FarmerId = farmer.Id,
            CropName = Rules.Text(dto.CropName, 100, "Crop"),
            Quantity = dto.Quantity,
            Unit = Rules.Unit(dto.Unit),
            PricePerUnit = dto.PricePerUnit,
            HarvestDate = dto.HarvestDate.Date,
            Description = description,
            ImageData = dto.ImageData,
        };
        _context.CropListings.Add(crop);
        await _context.SaveChangesAsync();
        return new IdResponseDto { Id = crop.Id };
    }

    public async Task<bool> CloseListingAsync(int id, UserDto caller)
    {
        var crop = await _context.CropListings.SingleOrDefaultAsync(c => c.Id == id);
        if (crop == null)
            return false;

        bool hasPermission =
            caller.Role == RoleNames.Admin
            || caller.Role == RoleNames.Officer
            || crop.FarmerId == caller.Id;
        if (!hasPermission)
            throw new Problem(403, "This action is not available for your role.");

        crop.IsAvailable = false;
        crop.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateListingAsync(int id, UpdateCropListingDto dto, UserDto caller)
    {
        var crop = await _context.CropListings.SingleOrDefaultAsync(c => c.Id == id);
        if (crop == null)
            return false;

        bool hasPermission = caller.Role == AgriConnect.Contracts.Enums.RoleNames.Admin || caller.Role == AgriConnect.Contracts.Enums.RoleNames.Officer || crop.FarmerId == caller.Id;
        if (!hasPermission)
            throw new Problem(403, "This action is not available for your role.");

        if (!string.IsNullOrWhiteSpace(dto.CropName))
            crop.CropName = Rules.Text(dto.CropName, 100, "Crop");

        if (dto.Quantity.HasValue)
        {
            Rules.Need(
                dto.Quantity.Value is > 0 and <= 1000000 && decimal.Round(dto.Quantity.Value, 2) == dto.Quantity.Value,
                "Enter a positive quantity with up to two decimals."
            );
            crop.Quantity = dto.Quantity.Value;
        }

        if (!string.IsNullOrWhiteSpace(dto.Unit))
            crop.Unit = Rules.Unit(dto.Unit);

        if (dto.PricePerUnit.HasValue)
        {
            Rules.Price(dto.PricePerUnit.Value);
            crop.PricePerUnit = dto.PricePerUnit.Value;
        }

        if (dto.HarvestDate.HasValue)
        {
            Rules.Need(
                dto.HarvestDate.Value.Year >= 2000 && dto.HarvestDate.Value.Date <= Rules.Today,
                "Use an actual harvest date, not a future date."
            );
            crop.HarvestDate = dto.HarvestDate.Value.Date;
        }

        if (dto.Description != null)
        {
            var desc = dto.Description.Trim();
            Rules.Need(desc.Length <= 500, "Description cannot exceed 500 characters.");
            crop.Description = desc;
        }

        if (dto.IsAvailable.HasValue)
            crop.IsAvailable = dto.IsAvailable.Value;

        if (dto.ImageData != null)
            crop.ImageData = string.IsNullOrWhiteSpace(dto.ImageData) ? null : dto.ImageData;

        crop.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteListingAsync(int id, UserDto caller)
    {
        var crop = await _context.CropListings.SingleOrDefaultAsync(c => c.Id == id);
        if (crop == null)
            return false;

        bool hasPermission = caller.Role == AgriConnect.Contracts.Enums.RoleNames.Admin || caller.Role == AgriConnect.Contracts.Enums.RoleNames.Officer || crop.FarmerId == caller.Id;
        if (!hasPermission)
            throw new Problem(403, "This action is not available for your role.");

        _context.CropListings.Remove(crop);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateImageAsync(int id, UserDto caller, string? imageData)
    {
        bool isStaff = caller.Role == AgriConnect.Contracts.Enums.RoleNames.Admin || caller.Role == AgriConnect.Contracts.Enums.RoleNames.Officer;
        var crop = await _context.CropListings.SingleOrDefaultAsync(c =>
            c.Id == id && (isStaff || c.FarmerId == caller.Id)
        );
        if (crop == null)
            return false;
        crop.ImageData = imageData;
        crop.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteImageAsync(int id, UserDto caller)
    {
        bool isStaff = caller.Role == AgriConnect.Contracts.Enums.RoleNames.Admin || caller.Role == AgriConnect.Contracts.Enums.RoleNames.Officer;
        var crop = await _context.CropListings.SingleOrDefaultAsync(c =>
            c.Id == id && (isStaff || c.FarmerId == caller.Id)
        );
        if (crop == null)
            return false;
        crop.ImageData = null;
        crop.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }
}
