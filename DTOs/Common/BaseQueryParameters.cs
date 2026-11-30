namespace ApiDemo.DTOs.Common;

public class BaseQueryParameters
{
    private const int MaxPageSize = 200;

    public int PageNumber { get; set; } = 1;

    private int _pageSize = 20;
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = (value > MaxPageSize) ? MaxPageSize : (value <= 0 ? 20 : value);
    }

    public string? SearchTerm { get; set; }

    public string? SortBy { get; set; }

    public bool IsDescending { get; set; } = false;
}
