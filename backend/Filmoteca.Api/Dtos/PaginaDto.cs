namespace Filmoteca.Api.Dtos;

// Envelope genérico de paginação: serve para qualquer listagem futura
public record PaginaDto<T>(
    List<T> Itens,
    int Pagina,
    int TamanhoPagina,
    int TotalItens,
    int TotalPaginas);
