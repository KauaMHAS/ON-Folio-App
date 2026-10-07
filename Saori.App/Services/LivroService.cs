using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class LivroService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public LivroService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    private async Task AnexarTokenAsync()
    {
        var token = await _authService.ObterTokenAsync();

        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token)
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool sucesso, string? erro)> CadastrarAsync(
        string titulo,
        string autor,
        string genero,
        string estado,
        List<FileResult> fotos,
        string? idioma = null,
        string? faixaEtaria = null)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent
        {
            { new StringContent(titulo), "Titulo" },
            { new StringContent(autor), "Autor" },
            { new StringContent(genero ?? ""), "Genero" },
            { new StringContent(estado ?? ""), "Estado" }
        };

        if (!string.IsNullOrWhiteSpace(idioma))
            content.Add(new StringContent(idioma), "Idioma");

        if (!string.IsNullOrWhiteSpace(faixaEtaria))
            content.Add(new StringContent(faixaEtaria), "FaixaEtaria");

        // Os streams ficam abertos até o PostAsync terminar
        var streams = new List<Stream>();
        try
        {
            foreach (var foto in fotos)
            {
                var stream = await foto.OpenReadAsync();
                streams.Add(stream);

                var fotoContent = new StreamContent(stream);
                fotoContent.Headers.ContentType =
                    new MediaTypeHeaderValue(foto.ContentType ?? "image/jpeg");

                content.Add(fotoContent, "Fotos", foto.FileName);
            }

            var resposta = await _http.PostAsync("api/livros", content);
            var corpo = await resposta.Content.ReadAsStringAsync();

            if (resposta.IsSuccessStatusCode)
                return (true, null);

            // A API devolve {"erro": "..."}; se vier outra coisa, mostra o texto cru
            try
            {
                var erro = System.Text.Json.JsonSerializer.Deserialize<ErroResponse>(
                    corpo, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (!string.IsNullOrWhiteSpace(erro?.Erro))
                    return (false, erro.Erro);
            }
            catch (System.Text.Json.JsonException) { /* não era JSON */ }

            var resumo = corpo.Length > 250 ? corpo[..250] + "..." : corpo;
            return (false, $"HTTP {(int)resposta.StatusCode}: {resumo}");
        }
        finally
        {
            foreach (var s in streams) s.Dispose();
        }
    }

    public async Task<List<LivroDto>> ObterMeusLivrosAsync()
    {
        await AnexarTokenAsync();

        var resposta = await _http.GetAsync("api/livros/meus");

        if (!resposta.IsSuccessStatusCode)
            return new List<LivroDto>();

        var livros = await resposta.Content
            .ReadFromJsonAsync<List<LivroDto>>() ?? new();

        // Carrega a primeira foto de cada livro.
        await Task.WhenAll(livros.Select(CarregarCapaAsync));

        return livros;
    }

    private async Task CarregarCapaAsync(LivroDto livro)
    {
        if (livro.FotosUrls.Count == 0)
            return;

        if (!Uri.TryCreate(livro.FotosUrls[0], UriKind.Absolute, out var endereco))
            return;

        try
        {
            // Nossa API usa o HttpClient do app; imagens do Supabase vão sem o token de login
            var bytes = await _authService.BaixarBytesAsync(endereco);

            // Cria um novo stream sempre que a imagem solicitar.
            livro.FotoCapa = ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Erro ao carregar a foto do livro {livro.IdLivro}: {ex.Message}");
        }
    }
    public async Task<bool> OferecerAsync(int idLivro)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PutAsync($"api/livros/{idLivro}/ofertar", null);
        return resposta.IsSuccessStatusCode;
    }

    private static async Task<string> LerErroAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();
        try
        {
            var erro = System.Text.Json.JsonSerializer.Deserialize<ErroResponse>(
                corpo, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return erro.Erro;
        }
        catch (System.Text.Json.JsonException) { }

        return $"Erro {(int)resposta.StatusCode} ao falar com o servidor.";
    }

    public async Task<(bool sucesso, string? erro)> EditarAsync(
        int idLivro, string titulo, string autor, string genero, string estado)
    {
        await AnexarTokenAsync();
        using var r = await _http.PutAsJsonAsync($"api/livros/{idLivro}", new { titulo, autor, genero, estado });
        return r.IsSuccessStatusCode ? (true, null) : (false, await LerErroAsync(r));
    }

    public async Task<(bool sucesso, string? erro)> ExcluirAsync(int idLivro)
    {
        await AnexarTokenAsync();
        using var r = await _http.DeleteAsync($"api/livros/{idLivro}");
        return r.IsSuccessStatusCode ? (true, null) : (false, await LerErroAsync(r));
    }

    public async Task<(bool sucesso, string? erro)> RemoverFotoAsync(int idLivro, int idFoto)
    {
        await AnexarTokenAsync();
        using var r = await _http.DeleteAsync($"api/livros/{idLivro}/fotos/{idFoto}");
        return r.IsSuccessStatusCode ? (true, null) : (false, await LerErroAsync(r));
    }

    public async Task<(LivroDto? livro, string? erro)> AdicionarFotosAsync(int idLivro, List<FileResult> fotos)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent();
        var streams = new List<Stream>();
        try
        {
            foreach (var foto in fotos)
            {
                var stream = await foto.OpenReadAsync();
                streams.Add(stream);

                var parte = new StreamContent(stream);
                parte.Headers.ContentType = new MediaTypeHeaderValue(foto.ContentType ?? "image/jpeg");
                content.Add(parte, "fotos", foto.FileName);
            }

            using var r = await _http.PostAsync($"api/livros/{idLivro}/fotos", content);
            if (!r.IsSuccessStatusCode) return (null, await LerErroAsync(r));

            return (await r.Content.ReadFromJsonAsync<LivroDto>(), null);
        }
        finally
        {
            foreach (var s in streams) s.Dispose();
        }
    }
}