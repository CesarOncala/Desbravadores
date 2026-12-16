# Build: docker build -t desbravadores-api .
# Run:   docker run -p 8080:8080 -e AppSettings__Secret=... -e ConnectionStrings__DefaultConnection=... desbravadores-api
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY Gameficacao/Desbravadores.csproj Gameficacao/
RUN dotnet restore Gameficacao/Desbravadores.csproj
COPY Gameficacao/ Gameficacao/
RUN dotnet publish Gameficacao/Desbravadores.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Desbravadores.dll"]
