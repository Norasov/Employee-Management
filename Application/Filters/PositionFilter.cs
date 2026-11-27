namespace Application.Filters;

public class PositionFilter
{
    public string? Title {get;set;}
    public int Page {get;set;} =1;
    public int PageSize {get;set;}=20;
}
