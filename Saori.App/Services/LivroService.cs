using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class LivroService
{
    private readonly HttpClient _http;
    public LivroService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool sucesso, string? erro)> CadastrarAsync(
     string titulo, string autor, string genero, string estado, List<FileResult> fotos)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent
    {
        { new StringContent(titulo), "Titulo" },
        { new StringContent(autor), "Autor" },
        { new StringContent(genero ?? ""), "Genero" },
        { new StringContent(estado ?? ""), "Estado" }
    };

        foreach (var foto in fotos)
        {
            var stream = await foto.OpenReadAsync();
            var fotoContent = new StreamContent(stream);
            fotoContent.Headers.ContentType = new MediaTypeHeaderValue(foto.ContentType ?? "image/jpeg");
            content.Add(fotoContent, "Fotos", foto.FileName); // mesmo nome "Fotos" pra cada uma — o ASP.NET Core junta tudo numa lista
        }

        var resposta = await _http.PostAsync("api/livros", content);

        if (resposta.IsSuccessStatusCode) return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível cadastrar o livro.");
    }

    public async Task<List<LivroDto>> ObterMeusLivrosAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/livros/meus");
        if (!resposta.IsSuccessStatusCode) return new List<LivroDto>();
        return await resposta.Content.ReadFromJsonAsync<List<LivroDto>>() ?? new();
    }
}