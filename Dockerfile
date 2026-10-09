FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia primeiro os arquivos dos projetos (aproveita o cache do restore)
COPY ["Saori.Api/Saori.Api.csproj", "Saori.Api/"]
COPY ["Saori.Domain/Saori.Domain.csproj", "Saori.Domain/"]
COPY ["Saori.Infrastructure/Saori.Infrastructure.csproj", "Saori.Infrastructure/"]

# Baixa as dependências
RUN dotnet restore "Saori.Api/Saori.Api.csproj"

# Copia o código dos projetos necessários
COPY ["Saori.Api/", "Saori.Api/"]
COPY ["Saori.Domain/", "Saori.Domain/"]
COPY ["Saori.Infrastructure/", "Saori.Infrastructure/"]

# Publica a API
WORKDIR "/src/Saori.Api"
RUN dotnet publish "Saori.Api.csproj" -c Release -o /app/publish --no-restore


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# O Render define a variável PORT; localmente cai em 8000
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8000} dotnet Saori.Api.dll"]