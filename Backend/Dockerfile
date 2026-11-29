# Multi-stage production build for StadiumHub ASP.NET Core 10 Web API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Domain/Domain.csproj Domain/
COPY Infrastructure/Infrastructure.csproj Infrastructure/
COPY Webapi/WebApi.csproj Webapi/
RUN dotnet restore Webapi/WebApi.csproj

COPY Domain/ Domain/
COPY Infrastructure/ Infrastructure/
COPY Webapi/ Webapi/
RUN dotnet publish Webapi/WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads

ENTRYPOINT ["sh", "-c", "exec dotnet WebApi.dll --urls http://0.0.0.0:${PORT:-8080}"]
