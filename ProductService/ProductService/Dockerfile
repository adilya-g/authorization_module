FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ProductService/ProductService/ProductService.csproj ProductService/ProductService/
RUN dotnet restore ProductService/ProductService/ProductService.csproj
COPY ProductService/ProductService/ ProductService/ProductService/
RUN dotnet publish ProductService/ProductService/ProductService.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "ProductService.dll"]
