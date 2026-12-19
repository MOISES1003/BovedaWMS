namespace BovedaWMS.Application.Common;

/// <summary>Sobre de listado uniforme (api-rest.md).</summary>
public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize);
