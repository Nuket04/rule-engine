# RuleEngine — Başka Projelere Entegrasyon ve Enjeksiyon Rehberi

Bu rehber, `RuleEngine` çekirdek kütüphanesini kendi .NET (ASP.NET Core, Worker Service, Minimal API, Clean Architecture vb.) projelerinize nasıl ekleyeceğinizi, DI (Dependency Injection) konteynerine nasıl kaydedeceğinizi, girdi/çıktı sözleşmelerini ve ileri seviye genişletme noktalarını adım adım açıklar.

> `RuleEngine` tamamen **domain-agnostik**tir: İçindeki `ExpenseRequest` yalnızca örnek/test amaçlıdır. Motoru kendi `OrderDto`, `LoanApplication`, `LeaveRequest` veya ham JSON verilerinizle doğrudan kullanabilirsiniz.

---

## 1. Kütüphaneyi Projenize Ekleme

### Seçenek A — Doğrudan Proje Referansı (Aynı Repo / Monorepo)
```powershell
dotnet add MyApp.Api/MyApp.Api.csproj reference path/to/src/RuleEngine/RuleEngine.csproj
```

### Seçenek B — Yerel NuGet Paketi Olarak Paketleme
`RuleEngine` sıfır harici bağımlılıklı bir `net8.0` kütüphanesidir. Başka çözümlerle paylaşmak için paketleyebilirsiniz:
```powershell
dotnet pack src/RuleEngine/RuleEngine.csproj -c Release -o ./artifacts
```
Oluşan `RuleEngine.1.0.0.nupkg` paketini şirket içi NuGet feed'inize veya yerel paket kaynağınıza ekleyip `dotnet add package RuleEngine` ile kurabilirsiniz.

---

## 2. Dependency Injection (DI) Kaydı

`RuleEngine` bileşenleri **stateless ve thread-safe** olarak tasarlanmıştır. Bu nedenle ASP.NET Core `Program.cs` (veya kendi `ServiceCollectionExtensions` sınıfınız) içinde güvenle **Singleton** olarak kaydedilebilirler:

```csharp
using RuleEngine.Domain.Time;
using RuleEngine.Engine;
using RuleEngine.Operators;
using RuleEngine.Parser;
using RuleEngine.Pipeline;
using RuleEngine.Simulation;

// 1. Operatör kayıt defteri (özel operatörlerinizi burada ekleyebilirsiniz)
builder.Services.AddSingleton(_ => OperatorRegistry.CreateDefault());

// 2. Saat soyutlaması (testlerde FixedClock ile değiştirilebilir)
builder.Services.AddSingleton<IClock>(SystemClock.Instance);

// 3. Yükleme anı doğrulama sınırları (opsiyonel özelleştirme)
builder.Services.AddSingleton(new RuleValidationOptions(
    MaxDepth: 10,
    MaxNodesPerRule: 100,
    RejectEmptyComposite: true,
    RejectDuplicateRuleIds: true));

// 4. Çekirdek motor bileşenleri
builder.Services.AddSingleton<JsonRuleParser>();
builder.Services.AddSingleton<RuleSetValidator>();
builder.Services.AddSingleton<RuleSetCache>();
builder.Services.AddSingleton<RuleEvaluator>();
builder.Services.AddSingleton<ApprovalPipeline>();
builder.Services.AddSingleton<DiffSimulator>();
```

---

## 3. Girdi ve Çıktı Sözleşmesi

### Girdiler (Input)
Motoru çalıştırırken iki girdi verirsiniz:
1. **Derlenmiş Kural Seti (`CompiledRuleSet`):**
   - Veritabanından, dosyadan, `appsettings`'ten veya dağıtık cache'ten okunan JSON kural metni `RuleSetCache` üzerinden alınır.
   - `GetOrAdd(cacheKey, json)` veya `GetOrAddByContentHash(json)` ilk çağrıda JSON'ı parse + validate edip bellekte tutar; sonraki isteklerde sıfır parse maliyetiyle aynı immutable nesneyi döner.
2. **Bağlam (Context):**
   - **Kendi C# DTO / Record / Entity nesneniz:** `pipeline.Execute(compiled, myDto)`
   - **Ham JSON string:** `pipeline.Execute(compiled, JsonRuleContext.FromJson(rawJson))`
   - **Özel veri kaynağı:** Kendi `IRuleContext` implementasyonunuz.

### Çıktı (Output — `EvaluationResult`)
`ApprovalPipeline.Execute(...)` daima bir `EvaluationResult` döner:

| Özellik | Tip | Kullanım Amacı |
| :--- | :--- | :--- |
| `Decision` | `RuleDecision` | `Allow`, `Deny` veya `RequireApproval` |
| `ApproverRoles` | `IReadOnlyList<string>` | `RequireApproval` durumunda onay beklenen roller |
| `MatchedRuleIds` | `IReadOnlyList<string>` | Eşleşen kural kimlikleri |
| `Reasons` | `IReadOnlyList<string>` | Kullanıcıya veya denetim kaydına yazılacak gerekçeler |
| `DefaultApplied` | `bool` | Eşleşme olmadığı için `default-deny` uygulanıp uygulanmadığı |
| `RuleSetVersion` | `string?` | Kararı üreten kural setinin versiyonu |
| `Trace` | `IReadOnlyList<RuleTrace>` | Her kuralın ve alt koşulun `PASS`/`FAIL` dökümü |

---

## 4. Gerçek Dünya Servis Entegrasyonu Örneği

Aşağıdaki örnekte kendi domain modeliniz (`OrderApprovalRequest`) ile çalışan bir servisin kural motorunu nasıl çağırdığı ve hataları nasıl yönettiği gösterilmiştir:

```csharp
using Microsoft.Extensions.Logging;
using RuleEngine.Domain.Rule;
using RuleEngine.Engine;
using RuleEngine.Parser;
using RuleEngine.Pipeline;

public sealed record CustomerProfile(string Segment, bool IsVip);
public sealed record OrderApprovalRequest(string OrderId, decimal TotalAmount, string Currency, CustomerProfile Customer);

public sealed class OrderAuthorizationService
{
    private readonly RuleSetCache _ruleCache;
    private readonly ApprovalPipeline _pipeline;
    private readonly ILogger<OrderAuthorizationService> _logger;

    public OrderAuthorizationService(
        RuleSetCache ruleCache,
        ApprovalPipeline pipeline,
        ILogger<OrderAuthorizationService> logger)
    {
        _ruleCache = ruleCache;
        _pipeline = pipeline;
        _logger = logger;
    }

    public EvaluationResult Authorize(OrderApprovalRequest order, string policyJson)
    {
        // 1. Kural JSON'ını içerik hash'iyle önbellekten al (ilk seferde parse + validate eder)
        CompiledRuleSet compiledPolicy;
        try
        {
            compiledPolicy = _ruleCache.GetOrAddByContentHash(policyJson);
        }
        catch (RuleParseException ex)
        {
            _logger.LogError(ex, "Kural JSON sözdizimi hatalı.");
            throw;
        }
        catch (RuleValidationException ex)
        {
            _logger.LogError("Kural doğrulama hataları: {Errors}",
                string.Join("; ", ex.Errors.Select(e => $"{e.Code}@{e.Path}")));
            throw;
        }

        // 2. Kendi DTO'nu doğrudan motora ver (dot-notation: "customer.segment", "customer.isVip")
        var result = _pipeline.Execute(compiledPolicy, order);

        // 3. Denetim (Audit) logu
        _logger.LogInformation(
            "Order={OrderId} Decision={Decision} Version={Version} DefaultApplied={DefaultApplied} Matched={Matched}",
            order.OrderId,
            result.Decision,
            result.RuleSetVersion,
            result.DefaultApplied,
            string.Join(",", result.MatchedRuleIds));

        return result;
    }
}
```

### Örnek Kural JSON'ı (Yukarıdaki `OrderApprovalRequest` için)
```json
{
  "version": "1.0",
  "conflictPolicy": "DENY_OVERRIDES",
  "rules": [
    {
      "id": "ORD-VIP-ALLOW",
      "name": "VIP Müşteri Otomatik Onay",
      "priority": 50,
      "condition": {
        "all": [
          { "field": "customer.isVip", "operator": "eq", "value": true },
          { "field": "totalAmount", "operator": "lte", "value": 50000 }
        ]
      },
      "action": {
        "decision": "ALLOW",
        "reason": "50.000 altındaki VIP siparişler otomatik onaylanır."
      }
    }
  ]
}
```

---

## 5. Kural Güncelleme ve Önbellek Yönetimi

- **İçerik Hash'i ile Otomatik Yenileme (`GetOrAddByContentHash`):** Veritabanından gelen JSON değiştiğinde hash otomatik değişir, yeni versiyon derlenir.
- **Anahtar Bazlı Yenileme (`GetOrAdd` + `Invalidate`):** Sabit bir anahtar (ör. `"order-policy"`) kullanıyorsanız, kural yönetim ekranından güncelleme yapıldığında `_ruleCache.Invalidate("order-policy")` çağırmanız yeterlidir.

---

## 6. Kendi Özel Operatörünüzü Ekleme (`IOperatorStrategy`)

Motorun desteklemediği alana özgü bir karşılaştırma gerektiğinde `IOperatorStrategy` uygulayıp `OperatorRegistry`'ye kaydetmeniz yeterlidir:

```csharp
using RuleEngine.Operators;

public sealed class EndsWithOperator : IOperatorStrategy
{
    public string Name => "endsWith";

    public OperatorResult Evaluate(object? actualValue, object? expectedValue)
    {
        if (actualValue is not string actual || expectedValue is not string suffix)
        {
            return OperatorResult.Fail("TYPE_MISMATCH");
        }

        return actual.EndsWith(suffix, StringComparison.Ordinal)
            ? OperatorResult.Pass()
            : OperatorResult.Fail();
    }
}

// Program.cs içinde kayıt:
builder.Services.AddSingleton(_ =>
    OperatorRegistry.CreateDefault()
        .Register(new EndsWithOperator()));
```
> Kayıt edilen yeni operatör otomatik olarak hem `RuleSetValidator` hem `RuleEvaluator` tarafından tanınır.

---

## 7. Canlıya Almadan Önce Dry-Run Etki Analizi (`DiffSimulator`)

Yeni bir kural versiyonunu (`v2`) üretimde aktive etmeden önce geçmiş talepler üzerinde etkisini ölçebilirsiniz:

```csharp
var baseline = parser.ParseAndValidate(v1Json);
var candidate = parser.ParseAndValidate(v2Json);

var cases = historicalOrders.Select(o => SimulationCase.FromObject(o.OrderId, o));
var report = diffSimulator.Compare(baseline, candidate, cases);

// report.ChangedCount, report.DecisionTransitions, report.ChangedItems
```

---

## 8. Kendi Testlerinizde Deterministik Zaman (`FixedClock`)

`effectiveFrom` / `effectiveTo` içeren kuralları kendi proje testlerinizde sistem saatine bağımlı olmadan test etmek için `FixedClock` enjekte edin:

```csharp
var clock = new FixedClock(new DateTimeOffset(2026, 6, 15, 10, 0, 0, TimeSpan.Zero));
var pipeline = new ApprovalPipeline(clock: clock);

var result = pipeline.Execute(compiledPolicy, myDto);
```
