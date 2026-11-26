using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;
using Saori.Infrastructure.Data;

namespace Saori.Api.Push;

/// <summary>
/// Roda em segundo plano: pega as notificações da fila e manda para os celulares pelo Firebase.
/// Sem a variável Firebase__CredenciaisJson configurada, o push fica desligado (o resto da API funciona normal).
/// </summary>
public class EnvioPushWorker : BackgroundService
{
    private readonly FilaPush _fila;
    private readonly IServiceScopeFactory _escopos;
    private readonly ILogger<EnvioPushWorker> _log;
    private readonly FirebaseMessaging? _firebase;

    public EnvioPushWorker(FilaPush fila, IServiceScopeFactory escopos, IConfiguration config, ILogger<EnvioPushWorker> log)
    {
        _fila = fila;
        _escopos = escopos;
        _log = log;

        var json = config["Firebase:CredenciaisJson"];
        if (string.IsNullOrWhiteSpace(json))
        {
            _log.LogWarning("Push desligado: configure Firebase__CredenciaisJson para ativar.");
            return;
        }

        try
        {
#pragma warning disable CS0618 // FromJson: a chave vem da nossa própria configuração, não do usuário
            var credencial = GoogleCredential.FromJson(json);
#pragma warning restore CS0618
            var app = FirebaseApp.DefaultInstance ?? FirebaseApp.Create(new AppOptions { Credential = credencial });
            _firebase = FirebaseMessaging.GetMessaging(app);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Push desligado: Firebase__CredenciaisJson inválido.");
        }
    }

    private static string Titulo(string tipo) => tipo switch
    {
        "match" => "Novo match! 📚",
        "mensagem" => "Nova mensagem",
        "encontro" => "Encontro",
        "confirmacao" => "Confirmação de troca",
        "concluida" => "Troca concluída! 🎉",
        "avaliacao" => "Nova avaliação",
        "suporte" => "Suporte On-Fólio",
        _ => "On-Fólio"
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _fila.Leitor.ReadAllAsync(stoppingToken))
        {
            if (_firebase is null) continue; // push desligado: só esvazia a fila

            try
            {
                await EnviarAsync(item, stoppingToken);
            }
            catch (Exception ex)
            {
                // Push é secundário: um erro aqui nunca derruba a API
                _log.LogWarning(ex, "Falha ao enviar push da notificação {Id}", item.IdNotificacao);
            }
        }
    }

    private async Task EnviarAsync(ItemPush item, CancellationToken ct)
    {
        using var escopo = _escopos.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<SaoriDbContext>();

        var tokens = await db.DispositivosPush
            .Where(d => d.LeitorId == item.LeitorId)
            .Select(d => d.Token)
            .ToListAsync(ct);

        if (tokens.Count == 0) return;

        var dados = new Dictionary<string, string>
        {
            ["tipo"] = item.Tipo,
            ["idNotificacao"] = item.IdNotificacao.ToString()
        };
        if (item.ReferenciaId is int refId) dados["referenciaId"] = refId.ToString();

        var mensagem = new MulticastMessage
        {
            Tokens = tokens,
            Notification = new Notification { Title = Titulo(item.Tipo), Body = item.Mensagem },
            Data = dados,
            Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = new AndroidNotification
                {
                    ChannelId = "notificacoes",
                    Icon = "ic_notificacao",
                    Color = "#5B1FA6",
                    // Mensagens da mesma conversa substituem a anterior em vez de empilhar
                    Tag = item.Tipo == "mensagem" && item.ReferenciaId is int m
                        ? $"chat_{m}"
                        : $"notif_{item.IdNotificacao}"
                }
            }
        };

        var resposta = await _firebase!.SendEachForMulticastAsync(mensagem, ct);

        // Celulares que desinstalaram o app (ou token vencido): apaga do banco
        var invalidos = resposta.Responses
            .Select((r, i) => (r, token: tokens[i]))
            .Where(x => x.r.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered
                                                          or MessagingErrorCode.InvalidArgument
                                                          or MessagingErrorCode.SenderIdMismatch)
            .Select(x => x.token)
            .ToList();

        if (invalidos.Count > 0)
            await db.DispositivosPush.Where(d => invalidos.Contains(d.Token)).ExecuteDeleteAsync(ct);
    }
}
