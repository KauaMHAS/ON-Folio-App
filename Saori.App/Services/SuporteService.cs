using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Saori.App.Models;

namespace Saori.App.Services;

/// <summary>Chamadas da API de suporte técnico (api/suporte).</summary>
public class SuporteService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    private static readonly JsonSerializerOptions OpcoesJson = new() { PropertyNameCaseInsensitive = true };

    public SuporteService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    private async Task AnexarTokenAsync()
    {
        var token = await _authService.ObterTokenAsync();
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<string> LerErroAsync(HttpResponseMessage resposta, string padrao)
    {
        try
        {
            var corpo = await resposta.Content.ReadAsStringAsync();
            var erro = JsonSerializer.Deserialize<ErroResponse>(corpo, OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return erro.Erro!;
        }
        catch { /* não era JSON */ }

        return padrao;
    }

    /// <summary>Modelo do celular, Android e versão do app: ajuda o suporte a entender o problema.</summary>
    public static string InfoDispositivo() =>
        $"{DeviceInfo.Manufacturer} {DeviceInfo.Model} · {DeviceInfo.Platform} {DeviceInfo.VersionString} · app {AppInfo.VersionString}";

    public async Task<List<ChamadoResumoDto>> ListarAsync()
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.GetAsync("api/suporte/chamados");
            if (!resposta.IsSuccessStatusCode) return new();
            return await resposta.Content.ReadFromJsonAsync<List<ChamadoResumoDto>>(OpcoesJson) ?? new();
        }
        catch { return new(); }
    }

    public async Task<ChamadoDetalheDto?> ObterAsync(int idChamado)
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.GetAsync($"api/suporte/chamados/{idChamado}");
            if (!resposta.IsSuccessStatusCode) return null;
            return await resposta.Content.ReadFromJsonAsync<ChamadoDetalheDto>(OpcoesJson);
        }
        catch { return null; }
    }

    public async Task<(int? idChamado, string? erro)> AbrirAsync(
        string categoria, string assunto, string descricao, FileResult? print)
    {
        try
        {
            await AnexarTokenAsync();

            using var conteudo = new MultipartFormDataContent
            {
                { new StringContent(categoria), "categoria" },
                { new StringContent(assunto), "assunto" },
                { new StringContent(descricao), "descricao" },
                { new StringContent(InfoDispositivo()), "infoDispositivo" }
            };

            Stream? stream = null;
            if (print is not null)
            {
                stream = await print.OpenReadAsync();
                var arquivo = new StreamContent(stream);
                arquivo.Headers.ContentType = new MediaTypeHeaderValue(
                    string.IsNullOrWhiteSpace(print.ContentType) ? "image/jpeg" : print.ContentType);
                conteudo.Add(arquivo, "print", print.FileName);
            }

            try
            {
                using var resposta = await _http.PostAsync("api/suporte/chamados", conteudo);
                if (!resposta.IsSuccessStatusCode)
                    return (null, await LerErroAsync(resposta, "Não foi possível enviar o chamado agora."));

                using var doc = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
                return (doc.RootElement.GetProperty("idChamado").GetInt32(), null);
            }
            finally
            {
                stream?.Dispose();
            }
        }
        catch (Exception ex)
        {
            return (null, $"Sem conexão com o servidor. ({ex.Message})");
        }
    }

    public async Task<(MensagemSuporteDto? mensagem, string? erro)> ResponderAsync(int idChamado, string texto)
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.PostAsJsonAsync($"api/suporte/chamados/{idChamado}/mensagens", new { texto });
            if (!resposta.IsSuccessStatusCode)
                return (null, await LerErroAsync(resposta, "Não foi possível enviar a mensagem."));

            return (await resposta.Content.ReadFromJsonAsync<MensagemSuporteDto>(OpcoesJson), null);
        }
        catch
        {
            return (null, "Sem conexão com o servidor.");
        }
    }
}
