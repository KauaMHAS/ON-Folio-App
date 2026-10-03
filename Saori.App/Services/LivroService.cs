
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
        List<FileResult> fotos)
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

            fotoContent.Headers.ContentType =
                new MediaTypeHeaderValue(
                    foto.ContentType ?? "image/jpeg");

            content.Add(
                fotoContent,
                "Fotos",
                foto.FileName);
        }

        var resposta = await _http.PostAsync(
            "api/livros", content);

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content
            .ReadFromJsonAsync<ErroResponse>();

        return (
            false,
            erro?.Erro ?? "Não foi possível cadastrar o livro."
        );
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
        await Task.WhenAll(
            livros.Select(CarregarCapaAsync));

        return livros;
    }

    private async Task CarregarCapaAsync(LivroDto livro)
    {
        if (livro.FotosUrls.Count == 0)
            return;

        var url = livro.FotosUrls[0];

        if (!Uri.TryCreate(
            url,
            UriKind.Absolute,
            out var endereco))
        {
            return;
        }

        try
        {
            // Utiliza o HttpClient configurado no MauiProgram.
            var bytes = await _http.GetByteArrayAsync(endereco);

            // Cria um novo stream sempre que a imagem solicitar.
            livro.FotoCapa = ImageSource.FromStream(
                () => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Erro ao carregar a foto do livro {livro.IdLivro}: {ex.Message}");
        }
    }
}
