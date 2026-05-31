FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["HeroSavings.sln", "./"]
COPY ["src/HeroSavings.Presentation/HeroSavings.Presentation.csproj", "src/HeroSavings.Presentation/"]
COPY ["src/HeroSavings.Application/HeroSavings.Application.csproj", "src/HeroSavings.Application/"]
COPY ["src/HeroSavings.Infrastructure/HeroSavings.Infrastructure.csproj", "src/HeroSavings.Infrastructure/"]
COPY ["src/HeroSavings.Domain/HeroSavings.Domain.csproj", "src/HeroSavings.Domain/"]
COPY ["tests/HeroSavings.Tests/HeroSavings.Tests.csproj", "tests/HeroSavings.Tests/"]

RUN dotnet restore "HeroSavings.sln"

COPY . .

RUN dotnet publish "src/HeroSavings.Presentation/HeroSavings.Presentation.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "HeroSavings.Presentation.dll"]
