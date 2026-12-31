# 建置階段：-aot 版的 SDK 映像檔多了 clang 等連結工具
FROM mcr.microsoft.com/dotnet/sdk:11.0-aot AS build
WORKDIR /src
# 先只複製專案檔再還原，程式碼改了也能重用這一層
COPY *.csproj ./
RUN dotnet restore -r linux-x64 -p:PublishAot=true
COPY . .
RUN dotnet publish --no-restore -c Release -r linux-x64 -p:PublishAot=true -o /app \
    && rm -f /app/*.dbg

# 執行階段：只有程式需要的系統程式庫，沒有 shell，也沒有套件管理員
FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=5s CMD ["./47-publishing-and-deployment", "healthcheck"]
ENTRYPOINT ["./47-publishing-and-deployment"]
CMD ["serve"]
