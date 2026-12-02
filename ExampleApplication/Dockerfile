FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ExampleApplication/ExampleApplication.csproj ExampleApplication/
RUN dotnet restore ExampleApplication/ExampleApplication.csproj
COPY ExampleApplication/ ExampleApplication/
RUN dotnet publish ExampleApplication/ExampleApplication.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "ExampleApplication.dll"]
