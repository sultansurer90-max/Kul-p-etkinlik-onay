FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ClubEventApproval.Api.csproj ./
RUN dotnet restore ClubEventApproval.Api.csproj

COPY . ./
RUN dotnet publish ClubEventApproval.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

RUN mkdir -p /app/logs
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "ClubEventApproval.Api.dll"]
