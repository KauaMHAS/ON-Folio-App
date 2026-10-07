FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src


# Copia primeiro os arquivos dos projetos
COPY ["Saori.Api/Saori.Api.csproj", "Saori.Api/"]
COPY ["Saori.Domain/Saori.Domain.csproj", "Saori.Domain/"]
COPY ["Saori.Infrastructure/Saori.Infrastructure.csproj", "Saori.Infrastructure/"]


# Baixa as dependências
RUN dotnet restore "Saori.Api/Saori.Api.csproj"


# Copia os códigos dos projetos necessários
COPY ["Saori.Api/", "Saori.Api/"]
COPY ["Saori.Domain/", "Saori.Domain/"]
COPY ["Saori.Infrastructure/", "Saori.Infrastructure/"]


# Publica a API
WORKDIR "/src/Saori.Api"

RUN dotnet publish "Saori.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8000

EXPOSE 8000

ENTRYPOINT ["dotnet", "Saori.Api.dll"]