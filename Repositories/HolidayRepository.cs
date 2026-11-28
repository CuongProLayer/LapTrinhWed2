using ApiDemo.Data;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Repositories;

public class HolidayRepository : IHolidayRepository
{
    private readonly AppDbContext _db;

    public HolidayRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Holiday>> GetAllActiveAsync()
    {
        return await _db.Holidays.Where(h => h.IsActive).OrderBy(h => h.Date).ToListAsync();
    }

    public async Task<List<Holiday>> GetHolidaysInRangeAsync(DateTime startDate, DateTime endDate)
    {
        var holidays = await _db.Holidays.Where(h => h.IsActive).ToListAsync();
        var result = new List<Holiday>();

        for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
        {
            var match = holidays.FirstOrDefault(h =>
                (h.Year.HasValue && h.Date.Date == date) ||
                (!h.Year.HasValue && h.Date.Day == date.Day && h.Date.Month == date.Month));

            if (match != null && !result.Contains(match))
            {
                result.Add(match);
            }
        }

        return result;
    }

    public async Task<bool> IsHolidayAsync(DateTime date)
    {
        var targetDate = date.Date;
        return await _db.Holidays.AnyAsync(h => h.IsActive && (
            (h.Year.HasValue && h.Date.Date == targetDate) ||
            (!h.Year.HasValue && h.Date.Day == targetDate.Day && h.Date.Month == targetDate.Month)));
    }

    public async Task<Holiday?> GetByIdAsync(int id)
    {
        return await _db.Holidays.FindAsync(id);
    }

    public async Task<Holiday> AddAsync(Holiday holiday)
    {
        await _db.Holidays.AddAsync(holiday);
        return holiday;
    }

    public void Update(Holiday holiday)
    {
        _db.Holidays.Update(holiday);
    }

    public void Delete(Holiday holiday)
    {
        _db.Holidays.Remove(holiday);
    }
}
