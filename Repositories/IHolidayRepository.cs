using ApiDemo.Models;

namespace ApiDemo.Repositories;

public interface IHolidayRepository
{
    Task<List<Holiday>> GetAllActiveAsync();
    Task<List<Holiday>> GetHolidaysInRangeAsync(DateTime startDate, DateTime endDate);
    Task<bool> IsHolidayAsync(DateTime date);
    Task<Holiday?> GetByIdAsync(int id);
    Task<Holiday> AddAsync(Holiday holiday);
    void Update(Holiday holiday);
    void Delete(Holiday holiday);
}
