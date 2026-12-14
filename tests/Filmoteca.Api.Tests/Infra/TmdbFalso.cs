using System.Net;
using System.Text;

namespace Filmoteca.Api.Tests.Infra;

// Substitui a "ponta" do HttpClient do TMDB: o TmdbClient roda de verdade, mas recebe respostas controladas
public class TmdbFalso : HttpMessageHandler
{
    public List<HttpRequestMessage> Requisicoes { get; } = [];

    // Liga para simular o TMDB fora do ar
    public bool ForaDoAr { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requisicoes.Add(request);

        if (ForaDoAr)
            return Responder(HttpStatusCode.InternalServerError, "{}");

        var caminho = request.RequestUri!.AbsolutePath;

        if (caminho.EndsWith("/search/movie"))
            return Responder(HttpStatusCode.OK, BuscaMatrix);

        if (caminho.EndsWith("/movie/603"))
            return Responder(HttpStatusCode.OK, DetalheMatrix);

        return Responder(HttpStatusCode.NotFound, """{ "status_message": "not found" }""");
    }

    // O mesmo handler é reaproveitado entre clientes: não pode ser descartado no meio do teste
    protected override void Dispose(bool disposing) { }

    private static Task<HttpResponseMessage> Responder(HttpStatusCode status, string json) =>
        Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

    private const string BuscaMatrix = """
        {
          "page": 1, "total_pages": 1, "total_results": 1,
          "results": [
            {
              "id": 603, "title": "Matrix", "original_title": "The Matrix",
              "release_date": "1999-03-30", "overview": "Um hacker descobre a verdade.",
              "poster_path": "/matrix.jpg"
            }
          ]
        }
        """;

    private const string DetalheMatrix = """
        {
          "id": 603, "title": "Matrix", "original_title": "The Matrix",
          "release_date": "1999-03-30", "overview": "Um hacker descobre a verdade.",
          "poster_path": "/matrix.jpg", "runtime": 136,
          "genres": [ { "id": 28, "name": "Ação" }, { "id": 878, "name": "Ficção científica" } ]
        }
        """;
}
