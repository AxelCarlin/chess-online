namespace Chess.Application.Contracts;

public sealed record Paginado<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize)
{
    public int TotalPaginas => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
