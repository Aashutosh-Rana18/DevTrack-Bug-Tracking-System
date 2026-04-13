FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DevTrack.API/*.csproj DevTrack.API/
COPY DevTrack.Application/*.csproj DevTrack.Application/
COPY DevTrack.Domain/*.csproj DevTrack.Domain/
COPY DevTrack.Infrastructure/*.csproj DevTrack.Infrastructure/
RUN dotnet restore DevTrack.API
COPY DevTrack.API/ DevTrack.API/
COPY DevTrack.Application/ DevTrack.Application/
COPY DevTrack.Domain/ DevTrack.Domain/
COPY DevTrack.Infrastructure/ DevTrack.Infrastructure/
RUN dotnet publish DevTrack.API -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DevTrack.API.dll"]
