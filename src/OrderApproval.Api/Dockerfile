FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY src/OrderApproval.Api/OrderApproval.Api.csproj src/OrderApproval.Api/
RUN dotnet restore src/OrderApproval.Api/OrderApproval.Api.csproj

COPY src/OrderApproval.Api/ src/OrderApproval.Api/
RUN dotnet publish src/OrderApproval.Api/OrderApproval.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "OrderApproval.Api.dll"]
