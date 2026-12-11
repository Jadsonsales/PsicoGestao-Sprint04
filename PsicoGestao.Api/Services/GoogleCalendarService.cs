using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Services;

public class GoogleCalendarService
{
    private readonly IConfiguration _config;

    public GoogleCalendarService(IConfiguration config) => _config = config;

    private GoogleAuthorizationCodeFlow CriarFlow()
    {
        var clientId = _config["GoogleCalendar:ClientId"] ?? "SEU_CLIENT_ID_GOOGLE";
        var clientSecret = _config["GoogleCalendar:ClientSecret"] ?? "SEU_CLIENT_SECRET_GOOGLE";

        return new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = clientId,
                ClientSecret = clientSecret
            },
            Scopes = new[] { CalendarService.Scope.CalendarEvents }
        });
    }

    public string ObterUrlAutorizacao(int profissionalId)
    {
        var redirectUri = _config["GoogleCalendar:RedirectUri"] ?? "http://localhost:5117/api/Agendamentos/google-callback";
        var flow = CriarFlow();
        var uri = flow.CreateAuthorizationCodeRequest(redirectUri);
        uri.State = profissionalId.ToString();
        return uri.Build().ToString();
    }

    public async Task<string> TrocarCodigoPorRefreshTokenAsync(string code)
    {
        var redirectUri = _config["GoogleCalendar:RedirectUri"] ?? "http://localhost:5117/api/Agendamentos/google-callback";
        var flow = CriarFlow();
        var token = await flow.ExchangeCodeForTokenAsync("user", code, redirectUri, CancellationToken.None);
        return token.RefreshToken ?? token.AccessToken;
    }

    public async Task<(string? EventId, string? MeetLink)> CriarEventoSincronizadoAsync(
        Profissional profissional,
        Paciente paciente,
        Agendamento agendamento)
    {
        // Se o psicólogo ainda não vinculou a conta Google, mantém o funcionamento local sem quebrar o agendamento
        if (string.IsNullOrWhiteSpace(profissional.GoogleRefreshToken))
        {
            var fakeMeet = agendamento.Modalidade == "ONLINE"
                ? $"https://meet.google.com/sim-{Guid.NewGuid().ToString()[..8]}"
                : null;
            return (null, fakeMeet);
        }

        var flow = CriarFlow();
        var credential = new UserCredential(flow, "user", new TokenResponse
        {
            RefreshToken = profissional.GoogleRefreshToken
        });

        var service = new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "PsicoGestao"
        });

        // Sigilo Ético (CFP/LGPD): Usa APENAS as iniciais do paciente no título do evento externo
        var novoEvento = new Event
        {
            Summary = $"Atendimento Clínico — {paciente.IniciaisAgenda}",
            Description = $"Sessão ({agendamento.Modalidade}) agendada via PsicoGestão.",
            Start = new EventDateTime
            {
                DateTimeDateTimeOffset = new DateTimeOffset(agendamento.DataInicio.ToUniversalTime()),
                TimeZone = "America/Sao_Paulo"
            },
            End = new EventDateTime
            {
                DateTimeDateTimeOffset = new DateTimeOffset(agendamento.DataFim.ToUniversalTime()),
                TimeZone = "America/Sao_Paulo"
            }
        };

        if (!string.IsNullOrWhiteSpace(paciente.Email))
        {
            novoEvento.Attendees = new List<EventAttendee>
            {
                new() { Email = paciente.Email }
            };
        }

        var request = service.Events.Insert(novoEvento, "primary");

        // Gera link real do Google Meet automaticamente se a modalidade for ONLINE
        if (agendamento.Modalidade == "ONLINE")
        {
            novoEvento.ConferenceData = new ConferenceData
            {
                CreateRequest = new CreateConferenceRequest
                {
                    RequestId = Guid.NewGuid().ToString(),
                    ConferenceSolutionKey = new ConferenceSolutionKey { Type = "hangoutsMeet" }
                }
            };
            request.ConferenceDataVersion = 1;
        }

        var criado = await request.ExecuteAsync();
        return (criado.Id, criado.HangoutLink);
    }

    public async Task CancelarEventoAsync(Profissional profissional, string? googleEventId)
    {
        if (string.IsNullOrWhiteSpace(profissional.GoogleRefreshToken) || string.IsNullOrWhiteSpace(googleEventId))
            return;

        var flow = CriarFlow();
        var credential = new UserCredential(flow, "user", new TokenResponse
        {
            RefreshToken = profissional.GoogleRefreshToken
        });

        var service = new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "PsicoGestao"
        });

        await service.Events.Delete("primary", googleEventId).ExecuteAsync();
    }
}