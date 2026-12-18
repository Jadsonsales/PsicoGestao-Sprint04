using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PsicoGestao.Api.Data;
using QuestPDF.Infrastructure; 
using PsicoGestao.Api.Services;

// Habilita comportamento legado de timestamps no PostgreSQL (evita erros com DateTime.Kind = Local/Unspecified)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// Este é o ponto de entrada principal da aplicação. Ele configura os serviços, middlewares e inicia o servidor web.
var builder = WebApplication.CreateBuilder(args); // Configura o construtor do aplicativo web, que é responsável por configurar os serviços e middlewares necessários para a aplicação.
QuestPDF.Settings.License = LicenseType.Community; // Define a licença do QuestPDF como Community

builder.Services.AddControllers() // Adiciona suporte a controladores, que são responsáveis por lidar com as requisições HTTP e retornar respostas apropriadas
    .AddJsonOptions(options => // Configura as opções de serialização JSON para ignorar ciclos de referência, evitando problemas de serialização quando há referências circulares entre objetos
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles; // Configura o serializador JSON para ignorar ciclos de referência, evitando problemas de serialização quando há referências circulares entre objetos
    });

var jwtKey = builder.Configuration["Jwt:Key"] ?? "ChaveSuperSecretaPsicoGestao2026_Minimo32Chars!"; // Obtém a chave JWT da configuração, ou usa uma chave padrão se não estiver definida. A chave deve ter no mínimo 32 caracteres para garantir segurança adequada.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme) // Adiciona autenticação JWT à aplicação, permitindo que os usuários se autentiquem usando tokens JWT
    .AddJwtBearer(options => // Configura as opções de autenticação JWT, incluindo validação do emissor, audiência, tempo de vida e chave de assinatura do token
    {
        options.TokenValidationParameters = new TokenValidationParameters // Define os parâmetros de validação do token JWT, garantindo que o token seja válido e seguro
        {
            ValidateIssuer = true, // Define que o emissor do token deve ser validado, garantindo que apenas tokens emitidos pelo emissor correto sejam aceitos
            ValidateAudience = true, // Define que a audiência do token deve ser validada, garantindo que apenas tokens destinados à audiência correta sejam aceitos
            ValidateLifetime = true, // Define que o tempo de vida do token deve ser validado, garantindo que tokens expirados não sejam aceitos
            ValidateIssuerSigningKey = true, // Define que a chave de assinatura do emissor deve ser validada, garantindo que o token seja assinado corretamente e possa ser validado pelo servidor
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "PsicoGestaoApi", // Define o emissor válido para o token JWT, garantindo que apenas tokens emitidos pelo emissor correto sejam aceitos
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "PsicoGestaoWeb", // Define o emissor e a audiência válidos para o token JWT, garantindo que apenas tokens emitidos pelo emissor correto e destinados à audiência correta sejam aceitos    
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)) // Cria uma chave de assinatura simétrica usando a chave JWT fornecida, garantindo que o token seja assinado corretamente e possa ser validado pelo servidor
        };
    });

builder.Services.AddAuthorization(); // Adiciona suporte à autorização, permitindo que a aplicação controle o acesso a recursos com base nas permissões do usuário
builder.Services.AddEndpointsApiExplorer(); // Adiciona suporte à exploração de endpoints da API, permitindo que ferramentas como o Swagger descubram e documentem os endpoints disponíveis na aplicação
builder.Services.AddSwaggerGen(c => // Adiciona suporte à geração de documentação Swagger para a API, permitindo que os desenvolvedores visualizem e testem os endpoints disponíveis na aplicação
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PsicoGestão API", Version = "v1" }); // Define as informações básicas da documentação Swagger, incluindo o título e a versão da API
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme // Adiciona uma definição de segurança para autenticação Bearer, permitindo que os desenvolvedores forneçam um token JWT ao testar os endpoints da API no Swagger
    {
        Description = "Insira o token JWT no formato: Bearer {seu_token}", // Define a descrição da definição de segurança, instruindo os desenvolvedores a fornecerem o token JWT no formato correto ao testar os endpoints da API no Swagger
        Name = "Authorization", // Define o nome do cabeçalho de autorização, que será usado para enviar o token JWT ao testar os endpoints da API no Swagger
        In = ParameterLocation.Header, // Define que o token JWT será enviado no cabeçalho da requisição HTTP ao testar os endpoints da API no Swagger
        Type = SecuritySchemeType.Http, // Define o tipo de esquema de segurança como HTTP
        Scheme = "bearer", // Define o esquema de autenticação como Bearer, indicando que o token JWT será enviado no cabeçalho da requisição HTTP
        BearerFormat = "JWT" // Define o formato do token como JWT, indicando que o token enviado no cabeçalho da requisição HTTP será um token JWT
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement // Adiciona um requisito de segurança para a documentação Swagger, garantindo que os desenvolvedores forneçam um token JWT válido ao testar os endpoints da API no Swagger
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [] // Define que o requisito de segurança se aplica à definição de segurança Bearer, garantindo que os desenvolvedores forneçam um token JWT válido ao testar os endpoints da API no Swagger
    });
});

var defaultDb = builder.Environment.IsProduction() // Verifica se o ambiente de execução é de produção. Se for, utiliza um banco de dados SQLite localizado em /tmp/psico_clinica.db; caso contrário, utiliza um banco de dados SQLite localizado em psico_clinica.db.
    ? "Data Source=/tmp/psico_clinica.db" // Define a string de conexão padrão para o banco de dados SQLite em produção, apontando para o arquivo localizado em /tmp/psico_clinica.db.
    : "Data Source=psico_clinica.db"; // Define a string de conexão padrão para o banco de dados SQLite em desenvolvimento, apontando para o arquivo localizado em psico_clinica.db.

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? defaultDb; // Obtém a string de conexão do banco de dados a partir da configuração, ou utiliza a string de conexão padrão definida anteriormente se não estiver configurada.

builder.Services.AddDbContext<AppDbContext>(options => // Adiciona o contexto do banco de dados à aplicação, usando PostgreSQL (Supabase) quando a string contiver Host= ou SQLite caso contrário.
{
    if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddCors(options => // Adiciona suporte ao CORS (Cross-Origin Resource Sharing) à aplicação, permitindo que a API seja acessada por clientes hospedados em diferentes domínios. Isso é útil para permitir que aplicativos web front-end consumam a API sem restrições de origem.'
{
    options.AddPolicy("AllowAll", policy => // Define uma política de CORS chamada "AllowAll", que permite que qualquer origem, método e cabeçalho acesse a API. Isso é útil para permitir que aplicativos web front-end consumam a API sem restrições de origem.
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()); // Configura a política de CORS para permitir qualquer origem, método e cabeçalho, garantindo que a API possa ser acessada por clientes hospedados em diferentes domínios sem restrições de origem.
});

// VALIDAÇÕES DE MODELOS

// Adiciona o serviço de transcrição de PDF e o serviço do Google Calendar
builder.Services.AddHttpClient<PsicoGestao.Api.Services.TranscricaoPdfService>();

// Adiciona o serviço do Google Calendar
builder.Services.AddScoped<PsicoGestao.Api.Services.GoogleCalendarService>();
// Adiciona o serviço de armazenamento Supabase
builder.Services.AddHttpClient<SupabaseStorageService>();

var app = builder.Build(); // Constrói o aplicativo web com base nas configurações definidas anteriormente, preparando-o para iniciar o servidor web e processar as requisições HTTP.

using (var scope = app.Services.CreateScope()) // Cria um escopo de serviço para garantir que os serviços sejam resolvidos corretamente durante a inicialização do aplicativo.
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var creator = db.Database.GetService<IRelationalDatabaseCreator>();

    try
    {
        if (!creator.CanConnect())
        {
            Console.WriteLine("Nao foi possivel conectar ao banco de dados.");
        }
        else
        {
            creator.CreateTables();
            Console.WriteLine("Tabelas criadas com sucesso no Supabase!");
        }
    }
    catch (Exception ex)
    {
        // Se as tabelas já existirem, ignora o erro para a API subir normalmente
        Console.WriteLine($"Aviso ao criar tabelas (podem ja existir): {ex.Message}");
    }
}

app.UseSwagger(); // Adiciona o middleware do Swagger à aplicação, permitindo que os desenvolvedores visualizem e testem os endpoints disponíveis na API por meio da interface do Swagger.
app.UseSwaggerUI(c => //    
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PsicoGestão API v1"); // Define o endpoint do Swagger para a documentação da API, permitindo que os desenvolvedores visualizem e testem os endpoints disponíveis na API por meio da interface do Swagger.
    c.RoutePrefix = string.Empty; //    
});

// Configura o middleware de roteamento, autenticação e autorização da aplicação, garantindo que as requisições HTTP sejam roteadas corretamente para os controladores, que os usuários sejam autenticados usando tokens JWT e que o acesso aos recursos seja controlado com base nas permissões do usuário.
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();