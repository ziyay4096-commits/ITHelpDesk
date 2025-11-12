# ITHelpDesk Platform

## Yapılandırma Şifreleri & Gizli Bilgiler

`appsettings.json` dosyaları artık örnek değer içermiyor; SQL bağlantı dizesi ve Telemetry API anahtarları gizli olarak iletilmeli.

### User Secrets ile yerel yapılandırma

```bash
cd src/ITHelpDesk.ServiceDesk.Api
dotnet user-secrets set "ConnectionStrings:ServiceDesk" "Server=(localdb)\MSSQLLocalDB;Database=ITHelpDeskDB;Trusted_Connection=True;TrustServerCertificate=True;"

cd ../ITHelpDesk.AgentTelemetry.Api
dotnet user-secrets set "ConnectionStrings:ServiceDesk" "Server=(localdb)\MSSQLLocalDB;Database=ITHelpDeskDB;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "AgentSecurity:ApiKeys:0" "local-dev-key"
```

> `AgentSecurity.ApiKeys` dizi olduğundan indeksli şekilde (`ApiKeys:0`, `ApiKeys:1` …) yazmanız yeterli.

### Sunucu / CI ortamı

```bash
set ConnectionStrings__ServiceDesk=Server=<host>;Database=ITHelpDeskDB;User Id=<user>;Password=<password>;TrustServerCertificate=True;
set AgentSecurity__ApiKeys__0=<your-prod-agent-key>
```

> Çift alt çizgi (`__`) iç içe config anahtarlarına karşılık gelir.

### CORS (Ön yüzler için)

Her iki API’de `Cors:AllowedOrigins` listesi var. Örnek:

```json
"Cors": {
  "AllowedOrigins": [
    "https://helpdesk.durkar.com",
    "https://dashboard.durkar.com"
  ]
}
```

Liste boş bırakılırsa bütün cross-origin istekler reddedilir. Geliştirme profilinde (`appsettings.Development.json`) localhost adresleri tanımlıdır.

## CI / CD Hatları

- `.github/workflows/ci.yml` GitHub Actions iş akışı sırasıyla `dotnet restore/build/test` adımlarını çalıştırır, API servislerini arka planda başlatır ve `scripts/ci/Run-SmokeTests.ps1` ile uçtan uca duman testini yürütür.
- Gerekli GitHub Secrets:
  - `CONNECTIONSTRINGS__SERVICEDESK`: CI runner’ın erişebildiği SQL Server bağlantı dizesi.
  - `AGENT_API_KEY`: Telemetry API’nin beklediği ajan anahtarı (liste için ilk eleman).
- Duman testi gerçek bir SQL sunucusu gerektirir. Runner’ın erişim yetkisini (IP allowlist, firewall vs.) ve gerekirse `scripts/deploy` SQL kurulum adımlarını pipeline’a eklemeyi unutmayın.

## Database Provisioning & Deployment Checklist

- **Initial schema setup**
  1. Execute `scripts/deploy/000_BaselineSchema.sql` against the target database to ensure all `svc`, `ops`, `perf`, `core`, `inv` schemas and base tables exist.
  2. Execute `scripts/deploy/ServiceDeskDb-Idempotent.sql` (generated from EF migrations) to apply/verify the latest structural changes, including the `AgentCore` tables.
- Subsequent deployments only require re-running the idempotent migration script (step 2). The baseline file is safe to rerun but generally not required once the database is provisioned.

## Deployment Checklist (On-Prem)

- Set the SQL Server connection string once per environment using the helper script:
  ```powershell
  cd deploy
  ./Set-ServiceDeskConnectionString.ps1 -ConnectionString "Server=SQL01;Database=ITHelpDeskDB;Integrated Security=True;TrustServerCertificate=True;" -MachineScope
  ```
- Ensure the machine has the EF tooling: `dotnet tool install --global dotnet-ef`
- Apply pending migrations whenever the model changes:
  ```powershell
  ./Invoke-ServiceDeskMigration.ps1
  ```
- Publish APIs (`dotnet publish`) and host via IIS/Kestrel/Windows Service as required.

## Agent Security & Configuration

- `ITHelpDesk.AgentTelemetry.Api` ajan API anahtarı denetimini `AgentSecurity` bölümü ile yönetir.
  - `RequireApiKey` false veya `ApiKeys` boş ise doğrulama devre dışıdır.
  - Ajanlar isteklere `HeaderName` ile belirtilen başlıkta uygun anahtarı eklemelidir.
- `Durkar.Agent` worker servisi varsayılan olarak `X-Api-Key` başlığıyla gönderim yapacak şekilde tasarlandı. `appsettings.json` içinde `Agent` bölümünde API adresi, ortam bilgisi ve istenirse anahtar değerleri yapılandırılabilir.
  ```json
  "Agent": {
    "ApiBaseUrl": "http://localhost:5000/",
    "ApiKey": "local-dev-key",
    "Environment": "Development"
  }
  ```
  - `ApiKey` boş bırakılırsa ajan anahtar göndermeden çalışır (yalnızca API buna izin veriyorsa).  
  - `HostnameOverride` ile özel makine adı gönderilebilir; varsayılan olarak sistem host adı kullanılır.

### Hızlı Telemetri Testi

- `scripts/Test-AgentTelemetry.ps1` aracı, register → heartbeat → performans akışı için hızlı bir doğrulama sağlar:
  ```powershell
  cd scripts
  ./Test-AgentTelemetry.ps1 -BaseUrl "http://localhost:5000" -ApiKey "local-dev-key"
  ```
  - `-Batch` anahtarı eklenirse `/performance/batch` uç noktası denenir.
  - Komut, mevcut policy bilgisini `/telemetry/policy/{kartId}` üzerinden de yazdırır.

## Dashboard Frontend

- `web/index.html` içindeki portal artık React tabanlı bir “Canlı Dashboard” bileşeni içerir ve ServiceDesk API’den `/api/dashboard` verisini çeker.
- Varsayılan olarak `http://localhost:5001` adresine bağlanır; farklı ortamlar için `web/app.js` dosyasındaki `serviceDeskBaseUrl` değerini güncelleyin.
- API ile tarayıcı arasında CORS engeli bulunuyorsa ServiceDesk API’ye uygun `AddCors` politikası ekleyin veya portalı aynı origin’den sunun.
- Dashboard verisi otomatik olarak 60 saniyede bir güncellenir, ayrıca arayüzdeki “Şimdi Yenile” düğmesi ile manuel yenileme yapılabilir.

## Telemetry Alert Notifications

- `Telemetry.AlertThresholds` CPU/RAM/Disk eşiklerini belirler.
- `Telemetry.AlertNotifications` ile bildirim kanallarını açabilirsiniz:
  ```json
  "Telemetry": {
    "AlertNotifications": {
      "Enabled": true,
      "Email": {
        "Enabled": true,
        "From": "alerts@example.local",
        "To": [ "noc@example.local" ],
        "SmtpHost": "smtp.example.local",
        "SmtpPort": 587,
        "EnableSsl": true,
        "Username": "alerts",
        "Password": "<secret>"
      },
      "WebhookEndpoints": [ "https://hooks.slack.com/services/..." ]
    }
  }
  ```
- Eşik aşımında Serilog loglarına ek olarak e-posta / webhook bildirimleri tetiklenir; değer normale döndüğünde “Resolved” bildirimi gönderilir.

## Otomasyon Scriptleri

- `scripts/Check-All.ps1`: API/DB sağlık kontrolü; SqlServer modülünü otomatik loader.
- `scripts/Test-AgentTelemetry.ps1`: register → heartbeat → performans senaryosu (`-PassThru` ile sonuç döndürür).
- `scripts/Test-API-Full.ps1`: Sağlık kontrolü + telemetri senaryosu + SQL doğrulaması (CI dostu).
- `scripts/Cleanup-AgentData.ps1`: Log arşivleme, metrik/heartbeat trim ve ops.CleanupLog kaydı.
- `scripts/ci/Run-SmokeTests.ps1`: CI pipeline’ında çalıştırılmak üzere `Test-API-Full.ps1` sarmalayıcısı (başarısızlıkta exit code 1).

