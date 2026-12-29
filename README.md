# RuleEngine (.NET 8)

Sıfır dış bağımlılıkla geliştirilmiş; iş kurallarını koddan ayrıştıran, **deterministik**, **açıklanabilir (*Explainable Decision Trace*)** ve **güvenli (*default-deny*)** kural motoru ve dinamik yetkilendirme çekirdeği.

## Mimari Genel Bakış

```mermaid
flowchart LR
    A["JSON Kural Tanımı"] --> B["JsonRuleParser & RuleSetValidator"]
    B --> C["CompiledRuleSet (Immutable AST)"]
    D["Bağlam (POCO / JSON)"] --> E["RuleEvaluator (11 Operatör)"]
    C --> E
    E --> F["ApprovalPipeline (Chain of Responsibility + ConflictPolicy)"]
    F --> G["EvaluationResult + Decision Trace"]
```

### Temel Özellikler
- **Sıfır Dış Bağımlılık:** `RuleEngine` ve `RuleEngine.Cli` yalnızca .NET 8 BCL (`System.Text.Json`, `System.Text.RegularExpressions`) kullanır.
- **Deklaratif Composite AST:** `all`, `any`, `not` ve yaprak düğümler; `eval` veya dinamik kod çalıştırma yok.
- **Yükleme Anı (Load-Time) Koruma Kalkanları:** Bilinmeyen operatör reddi, `MaxDepth` (10), `MaxNodesPerRule` (100), boş `all`/`any`, yinelenen kural ID, ters geçerlilik tarihi ve eksik `approverRole` doğrulaması.
- **11 Yerleşik Operatör (Katı Tip Kontrollü):** `eq`, `neq`, `gt`, `gte`, `lt`, `lte`, `between`, `in`, `contains`, `startsWith` ve ReDoS zaman aşımı korumalı `regex`.
- **Güvenli Bağlam Okuyucu:** `ObjectRuleContext` (reflection önbellekli) ve `JsonRuleContext` ile dot-notation (`user.department.code`) erişimi; eksik/null alanlarda çökmeden `FIELD_MISSING` / `TYPE_MISMATCH` izi.
- **4 Çakışma Çözümleme Politikası:** `DENY_OVERRIDES` (varsayılan), `FIRST_MATCH`, `HIGHEST_PRIORITY`, `COLLECT_ALL`.
- **Versiyonlama ve Deterministik Zaman:** Kural ve kural seti düzeyinde `effectiveFrom` / `effectiveTo` + enjekte edilebilir `IClock` (`SystemClock`, `FixedClock`).
- **Dry-Run Etki Analizi:** `DiffSimulator` ile `v1` ve `v2` kural setlerini toplu talep veri seti üzerinde karşılaştırıp karar/rol geçişlerini raporlama.
- **Yüksek Verim:** `RuleSetCache` + `CompiledRuleSet` ile 10.000 tam değerlendirme (trace dahil) ~60–80 ms (~130.000+ değerlendirme/sn).

---

## Proje Yapısı

```text
RuleEngineSandbox/
├── src/
│   ├── RuleEngine/          # Sıfır bağımlılıklı çekirdek kütüphane (Domain, Operators, Parser, Engine, Pipeline, Simulation)
│   └── RuleEngine.Cli/      # İnce CLI sargısı (evaluate, diff)
├── tests/
│   └── RuleEngine.Tests/    # 82 birim, entegrasyon, güvenlik, simülasyon, benchmark ve CLI testi
├── samples/                 # Terminalden hemen denenebilir sentetik JSON kural ve talep dosyaları
└── docs/
    └── adr/                 # Mimari Karar Kayıtları (ADR-001, ADR-002, ADR-003)
```

---

## Hızlı Kullanım

### 1. C# Kütüphanesi Olarak

```csharp
using RuleEngine.Domain.Context;
using RuleEngine.Engine;
using RuleEngine.Pipeline;

var cache = new RuleSetCache();
var compiled = cache.GetOrAdd("expense-v1", File.ReadAllText("samples/rules-v1.json"));

var pipeline = new ApprovalPipeline();
var result = pipeline.Execute(compiled, new ExpenseRequest(
    RequestId: "EXP-2026-0042",
    Amount: 18500m,
    Currency: "TRY",
    Department: "Engineering",
    RequesterRole: "SeniorDeveloper",
    IsWeekend: false,
    HasReceipt: true));

// result.Decision       -> RuleDecision.RequireApproval
// result.ApproverRoles  -> ["EngineeringManager"]
// result.MatchedRuleIds -> ["R-002"]
// result.Trace          -> Her kural ve alt koşul için PASS/FAIL açıklaması
```

### 2. CLI Üzerinden

Tekil talep değerlendirme:
```powershell
dotnet run --project src/RuleEngine.Cli -- evaluate --rules samples/rules-v1.json --input samples/request.json
```

`v1` ve `v2` kural setleri arasında etki analizi (`diff`):
```powershell
dotnet run --project src/RuleEngine.Cli -- diff --old samples/rules-v1.json --new samples/rules-v2.json --dataset samples/dataset.json
```

### 3. Testleri Çalıştırma

```powershell
dotnet test RuleEngine.sln
```

---

## Dokümantasyon ve Mimari Karar Kayıtları (ADR)

- [Proje Dokümantasyonu (Mimari, Şema, Operatörler, Politikalar)](docs/proje-dokumantasyonu.md)
- [Başka Projelere Entegrasyon ve Enjeksiyon Rehberi (DI, Girdi/Çıktı, Özel Operatörler)](docs/entegrasyon-ve-enjekte-rehberi.md)
- [ADR-001: Neden `eval` Yerine Deklaratif AST?](docs/adr/001-no-eval-declarative-ast.md)
- [ADR-002: Neden `Default-Deny` ve Katı Tip Kontrolü?](docs/adr/002-default-deny-and-strict-types.md)
- [ADR-003: Neden Çakışma Çözümleme Politikaları Strateji Olarak Ayrıldı?](docs/adr/003-pluggable-conflict-policies.md)
