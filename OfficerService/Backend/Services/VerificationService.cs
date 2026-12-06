using System.Text.Json;
using AgriConnect.Contracts.DTOs;
using AgriConnect.Hosting;
using Microsoft.EntityFrameworkCore;
using OfficerService.Data;
using OfficerService.DTOs;
using OfficerService.IServices;
using OfficerService.Models;

namespace OfficerService.Services;

public class VerificationService : IVerificationService
{
    private readonly OfficerDbContext _context;
    private readonly PeerClient _peers;

    public VerificationService(OfficerDbContext context, PeerClient peers)
    {
        _context = context;
        _peers = peers;
    }

    public async Task<List<VerificationDto>> GetVerificationsAsync(
        int? request = null,
        int? farmer = null,
        int? officer = null,
        string? district = null
    )
    {
        var rows = await _context
            .Verifications.AsNoTracking()
            .Include(v => v.Officer)
            .Where(v =>
                (request == null || v.SupplyRequestId == request)
                && (farmer == null || v.FarmerId == farmer)
                && (officer == null || v.OfficerId == officer)
                && (district == null || v.District == district)
            )
            .OrderByDescending(v => v.Id)
            .ToListAsync();
        return rows.Select(v => new VerificationDto
            {
                SupplyRequestId = v.SupplyRequestId,
                Status = v.Status,
                Remarks = v.Remarks,
                ComplianceStatus = v.ComplianceStatus,
                ApprovedQuotationIds = DeserializeApprovedQuotationIds(v.ApprovedQuotationIds),
                OfficerName = v.Officer.FullName,
                VerifiedAt = v.VerifiedAt,
            })
            .ToList();
    }

    private static int[] DeserializeApprovedQuotationIds(string value)
    {
        using var document = JsonDocument.Parse(value);
        var root = document.RootElement;
        return root.ValueKind switch
        {
            JsonValueKind.Array => root.Deserialize<int[]>() ?? Array.Empty<int>(),
            JsonValueKind.Number => new[] { root.GetInt32() },
            JsonValueKind.Null => Array.Empty<int>(),
            _ => throw new JsonException("Invalid approved quotation IDs."),
        };
    }

    public async Task<VerificationDto> CreateVerificationAsync(
        CreateVerificationDto dto,
        UserDto officer
    )
    {
        var request = (
            await _peers.GetAsync<List<SupplyRequestDto>>(
                "farmer",
                $"requests?id={dto.SupplyRequestId}"
            )
        ).SingleOrDefault();
        if (
            request == null
            || (request.AssignedOfficerId != officer.Id && request.AssignedOfficerId != 0)
            || request.District != officer.District
        )
            throw Problem.Missing("Assigned request");
        if (
            request.Status is "OrderConfirmed" or "Confirmed" or "Completed"
            || await _context.Verifications.AnyAsync(v => v.SupplyRequestId == request.Id)
        )
            throw Problem.Conflict("This request has already been reviewed.");
        Rules.Need(dto.Status is "Approved" or "Rejected", "Choose approve or reject.");
        Rules.Need(
            dto.ComplianceStatus is "Compliant" or "Non-compliant",
            "Select a compliance result."
        );
        var reason = Rules.Text(dto.Remarks, 500, "Suitability / decision reason");
        var ids = dto.ApprovedQuotationIds.Distinct().ToArray();
        if (dto.Status == "Approved")
        {
            var quotes = await _peers.GetAsync<List<QuotationDto>>(
                "supplier",
                $"quotes?request={request.Id}"
            );
            Rules.Need(
                dto.ComplianceStatus == "Compliant"
                    && ids.Length > 0
                    && ids.All(id => quotes.Any(q => q.Id == id)),
                "Approval requires a compliant request and at least one matching quotation."
            );
        }
        else
            ids = Array.Empty<int>();
        await _context.EnsureProfileAsync(officer);
        // Store the exact eligible quotation IDs. A later bid cannot enter an old approval.
        _context.Verifications.Add(
            new Verification
            {
                SupplyRequestId = request.Id,
                FarmerId = request.FarmerId,
                District = request.District,
                OfficerId = officer.Id,
                Status = dto.Status,
                Remarks = reason,
                ComplianceStatus = dto.ComplianceStatus,
                ApprovedQuotationIds = JsonSerializer.Serialize(ids),
            }
        );
        await _context.SaveChangesAsync();
        return (await GetVerificationsAsync(request: request.Id)).Single();
    }
}
