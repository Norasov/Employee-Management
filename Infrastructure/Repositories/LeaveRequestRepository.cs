using Application.Interfaces.Repositories;
using Application.Mappings;
using Domain.Enums;
using Domain.Models;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class LeaveRequestRepository(AppDbContext context) : ILeaveRequestRepository
{
    private readonly AppDbContext _context = context;
    public async Task<bool> CreateLeaveRequestAsync(LeaveRequest leaveRequest)
    {
        _context.LeaveRequests.Add(leaveRequest);
        return await _context.SaveChangesAsync() > 0;
    }
    public async Task<List<LeaveRequestInfo>> GetLeaveRequestsAsync(LeaveStatus? status)
    {
        var query = _context.LeaveRequests.AsNoTracking();

        if (status.HasValue)
            query = query.Where(l => l.Status == status.Value);

        return await query
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .ToInfo()
            .ToListAsync();
    }

    public async Task<LeaveRequest?> GetLeaveRequestByIdAsync(int id)
    {
        return await _context.LeaveRequests
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<bool> ChangeStatusAsync(int id, LeaveStatus status)
    {
        var changed = await _context.LeaveRequests
                    .Where(l => l.Id == id && l.Status == LeaveStatus.Pending)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, status));

        return changed > 0;
    }

    public async Task<bool> HasOverlappingLeaveRequestAsync(int employeeId, DateTime startDate, DateTime endDate)
    {
        return await _context.LeaveRequests.AnyAsync(l =>
                    l.EmployeeId == employeeId &&
                    (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved) &&
                    l.StartDate <= endDate &&
                    l.EndDate >= startDate);
    }
}
