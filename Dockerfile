# Estágio de Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PsicoGestao.Api/PsicoGestao.Api.csproj", "PsicoGestao.Api/"]
RUN dotnet restore "PsicoGestao.Api/PsicoGestao.Api.csproj"

COPY . .
WORKDIR "/src/PsicoGestao.Api"
RUN dotnet publish "PsicoGestao.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Estágio de Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PsicoGestao.Api.dll"]