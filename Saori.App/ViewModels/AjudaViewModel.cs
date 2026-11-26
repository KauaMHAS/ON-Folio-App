using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

/// <summary>Central de Ajuda: perguntas frequentes + acesso ao suporte.</summary>
public partial class AjudaViewModel : ObservableObject
{
    private readonly SuporteService _suporte;
    public AjudaViewModel(SuporteService suporte) => _suporte = suporte;

    // Quantos chamados têm resposta do suporte que a pessoa ainda não viu
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemRespostaNova))]
    [NotifyPropertyChangedFor(nameof(TextoRespostaNova))]
    private int respostasNovas;

    public bool TemRespostaNova => RespostasNovas > 0;
    public string TextoRespostaNova => RespostasNovas == 1 ? "1 resposta nova" : $"{RespostasNovas} respostas novas";

    public List<SecaoFaq> Secoes { get; } = new()
    {
        new SecaoFaq
        {
            Icone = "👤", Titulo = "Conta",
            Perguntas =
            {
                new() { Pergunta = "Como altero meu e-mail ou minha senha?",
                        Resposta = "Vá em Configurações > Conta e toque em \"Alterar e-mail\" ou \"Alterar senha\". Por segurança, o app pede a sua senha atual para confirmar." },
                new() { Pergunta = "Entrei com Google ou Facebook. Tenho senha?",
                        Resposta = "Não. Quem entra com Google ou Facebook usa sempre o mesmo botão para entrar. Se precisar de uma senha, abra um chamado que o suporte te ajuda." },
                new() { Pergunta = "Não estou recebendo notificações no celular.",
                        Resposta = "Confira se o On-Fólio tem permissão de notificação em Configurações do Android > Apps > ON-Folio > Notificações. Depois saia da conta e entre de novo para o celular ser registrado outra vez." },
                new() { Pergunta = "Como excluo minha conta?",
                        Resposta = "Em Configurações > Conta > Excluir conta. Isso apaga para sempre seus livros, matches e conversas." }
            }
        },
        new SecaoFaq
        {
            Icone = "📚", Titulo = "Match e trocas",
            Perguntas =
            {
                new() { Pergunta = "Como funciona o match?",
                        Resposta = "Na aba Match você escolhe um livro seu para oferecer e desliza pelos livros de outras pessoas. Quando você curte um livro e o dono dele curte o seu, dá match e vocês podem conversar." },
                new() { Pergunta = "Curti um livro sem querer. E agora?",
                        Resposta = "No Descobrir, toque em \"Curtidos\". Enquanto o livro ainda não deu match, dá para desfazer o like." },
                new() { Pergunta = "Recusei um livro sem querer.",
                        Resposta = "No Descobrir, toque em \"Recusados\" e depois em \"Reconsiderar\". O livro volta a aparecer para você." },
                new() { Pergunta = "Como cancelo um match?",
                        Resposta = "Abra a conversa, toque no nome da pessoa para ver o perfil e use \"Cancelar match\". Depois que a troca for concluída não dá mais para cancelar." },
                new() { Pergunta = "Como a troca é concluída?",
                        Resposta = "Depois de se encontrarem e trocarem os livros, os dois tocam em \"Confirmar troca\" no perfil um do outro. Quando os dois confirmam, a troca vai para Trocas > Finalizadas e vocês podem se avaliar." }
            }
        },
        new SecaoFaq
        {
            Icone = "📍", Titulo = "Encontros e pontos de troca",
            Perguntas =
            {
                new() { Pergunta = "O que é um ponto de troca?",
                        Resposta = "São bibliotecas parceiras aprovadas pelo On-Fólio, lugares públicos e seguros para fazer a troca. Elas aparecem na tela de propor encontro." },
                new() { Pergunta = "Como marco um encontro?",
                        Resposta = "No chat, toque em \"Combinar encontro\", escolha o ponto de troca, a data e o horário. A outra pessoa recebe a proposta e pode aceitar ou recusar." },
                new() { Pergunta = "Não aparece nenhum ponto de troca.",
                        Resposta = "Os pontos aparecem de acordo com o estado do seu perfil. Confira se o estado está certo em Perfil > Editar perfil." }
            }
        },
        new SecaoFaq
        {
            Icone = "🛡️", Titulo = "Segurança",
            Perguntas =
            {
                new() { Pergunta = "Alguém foi desrespeitoso comigo.",
                        Resposta = "Abra um chamado na categoria \"Denúncia\" contando o que aconteceu e o nome da pessoa. Se puder, anexe um print. A equipe analisa todas as denúncias." },
                new() { Pergunta = "Dicas para uma troca segura",
                        Resposta = "Prefira os pontos de troca parceiros, marque em horário comercial, avise alguém de confiança e não compartilhe dados pessoais além do necessário." }
            }
        }
    };

    [RelayCommand]
    private void AlternarPergunta(PerguntaFaq pergunta) => pergunta.Aberta = !pergunta.Aberta;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var chamados = await _suporte.ListarAsync();
        RespostasNovas = chamados.Count(c => c.RespostaNova);
    }

    [RelayCommand] private Task FalarComSuporteAsync() => Shell.Current.GoToAsync("novo-chamado");
    [RelayCommand] private Task MeusChamadosAsync() => Shell.Current.GoToAsync("meus-chamados");
    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
