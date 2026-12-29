# RuleEngine (.NET 8) — Proje Dokümantasyonu

Bu doküman, **RuleEngine** projesinin amacını, kapsamını, katmanlı mimarisini, JSON kural şemasını, operatör ve çakışma politikalarını, güvenlik önlemlerini ve performans özelliklerini uçtan uca açıklar.

---

## 1. Amaç ve Çözdüğü Problem

Kurumsal uygulamalarda (finansal masraf onayı, kredi değerlendirme, e-ticaret risk/kampanya yönetimi, İK izin akışları, dinamik yetkilendirme / IAM) karar ve onay mantığı zamanla uygulama kodunun içine gömülü, bakımı zor `if/else` yığınlarına dönüşür.

**RuleEngine**, iş kurallarını uygulama kodundan ayrıştırarak:
- Harici **JSON** olarak tanımlanabilen,
- Yan etkisiz (*stateless*) ve **deterministik**,
- Sadece `true/false` değil adım adım gerekçe üreten (**Explainable Decision Trace**),
- Hatalı/eksik girdilerde veya eşleşme olmadığında güvenli tarafta kalan (**Default-Deny / Fail-Closed**),
- **Sıfır dış bağımlılıklı** (.NET 8 BCL)

yeniden kullanılabilir bir karar çekirdeği sunar.

---

## 2. Kapsam Sınırları

### Kapsam İçi (In-Scope)
- JSON tabanlı deklaratif kural tanımlama ve immutable **Composite AST** (`all`, `any`, `not`, yaprak koşullar)
- Yükleme anı (*load-time*) şema ve güvenlik doğrulaması (`MaxDepth`, `MaxNodesPerRule`, bilinmeyen operatör, boş kompozit, yinelenen ID, ters tarih aralığı, eksik `approverRole`)
- 11 yerleşik, katı tip kontrollü operatör ve genişletilebilir `OperatorRegistry`
- POCO/record (`ObjectRuleContext`) ve ham JSON (`JsonRuleContext`) bağlamları üzerinde dot-notation (`user.department.code`) güvenli alan okuma
- 4 ayrıştırılmış çakışma çözümleme politikası (`DENY_OVERRIDES`, `FIRST_MATCH`, `HIGHEST_PRIORITY`, `COLLECT_ALL`)
- Kural/kural seti versiyonlama, geçerlilik tarih aralığı (`effectiveFrom`/`effectiveTo`) ve deterministik `IClock`
- İki kural versiyonunu toplu veri seti üzerinde karşılaştıran `DiffSimulator` (*Dry-Run* etki analizi)
- `CompiledRuleSet` ve `RuleSetCache` ile yüksek verimli bellek içi değerlendirme
- Sıfır bağımlılıklı CLI aracı (`RuleEngine.Cli`: `evaluate` ve `diff`)

### Kapsam Dışı (Out-of-Scope)
- Görsel sürükle-bırak kural editörü (Web UI)
- Veritabanı, dağıtık cache veya mesaj kuyruğu zorunluluğu
- Kurallar içinde rastgele kod/script çalıştırma (`eval`, dinamik derleme)
- Değerlendirme sırasında dış API çağrısı yapan asenkron operatörler

---

## 3. Mimari Genel Bakış

Sistem, tek yönlü ve yan etkisiz veri akışına sahip katmanlardan oluşur:

```mermaid
flowchart LR
    A["JSON Kural Tanımı"] --> B["JsonRuleParser & RuleSetValidator"]
    B --> C["CompiledRuleSet / RuleSetCache"]
    D["Bağlam (DTO / JSON)"] --> E["RuleEvaluator (11 Operatör)"]
    C --> E
    E --> F["ApprovalPipeline (Chain of Responsibility + ConflictPolicy)"]
    F --> G["EvaluationResult + Decision Trace"]
```

### Klasör ve Katman Yapısı

| Katman | Konum | Sorumluluk | Kullanılan Desen |
| :--- | :--- | :--- | :--- |
| **Domain** | `src/RuleEngine/Domain/` | Bağlam okuyucular (`IRuleContext`, `ObjectRuleContext`, `JsonRuleContext`), AST düğümleri, kural/aksiyon modelleri, `EvaluationResult`, `NodeTrace`, `IClock` | Composite, Value Object |
| **Operators** | `src/RuleEngine/Operators/` | `IOperatorStrategy`, `OperatorRegistry` ve 11 yerleşik operatör | Strategy, Registry |
| **Parser** | `src/RuleEngine/Parser/` | `JsonRuleParser` ve yükleme anı koruma kalkanı `RuleSetValidator` | Parser, Validator |
| **Engine** | `src/RuleEngine/Engine/` | `RuleEvaluator`, önceden sıralanmış `CompiledRuleSet` ve `RuleSetCache` | Interpreter, Cache |
| **Pipeline** | `src/RuleEngine/Pipeline/` | `ApprovalPipeline`, zincir halkaları ve 4 çakışma çözümleme stratejisi | Chain of Responsibility, Strategy |
| **Simulation** | `src/RuleEngine/Simulation/` | `DiffSimulator` ile `v1` vs `v2` dry-run etki analizi | Facade / Comparator |
| **CLI** | `src/RuleEngine.Cli/` | Terminalden `evaluate` ve `diff` komutlarını çalıştıran ince sargı | CLI Wrapper |

---

## 4. JSON Kural Şeması Referansı

```json
{
  "version": "1.0",
  "conflictPolicy": "DENY_OVERRIDES",
  "effectiveFrom": "2026-01-01T00:00:00Z",
  "effectiveTo": "2026-12-31T23:59:59Z",
  "rules": [
    {
      "id": "R-001",
      "name": "Faturasız Yüksek Tutar Reddi",
      "priority": 100,
      "effectiveFrom": "2026-01-01T00:00:00Z",
      "effectiveTo": "2026-12-31T23:59:59Z",
      "condition": {
        "all": [
          { "field": "amount", "operator": "gt", "value": 5000 },
          { "field": "hasReceipt", "operator": "eq", "value": false }
        ]
      },
      "action": {
        "decision": "DENY",
        "reason": "5000 TRY üzerindeki masraflarda fatura zorunludur."
      }
    },
    {
      "id": "R-002",
      "name": "Mühendislik Yönetici Onayı",
      "priority": 50,
      "condition": {
        "all": [
          { "field": "department", "operator": "in", "value": ["Engineering", "Platform"] },
          { "field": "amount", "operator": "gt", "value": 10000 },
          { "not": { "field": "requesterRole", "operator": "eq", "value": "VP" } }
        ]
      },
      "action": {
        "decision": "REQUIRE_APPROVAL",
        "approverRole": "EngineeringManager",
        "reason": "10000 TRY üzeri mühendislik masrafları yönetici onayı gerektirir."
      }
    }
  ]
}
```

### Koşul Düğüm Tipleri
- **Yaprak (`LeafCondition`):** `{ "field": "user.department.code", "operator": "eq", "value": "ENG-01" }`
- **Tümü (`AllCondition`):** `{ "all": [ ... ] }` — tüm alt koşullar sağlanmalıdır (`AND`).
- **Herhangi Biri (`AnyCondition`):** `{ "any": [ ... ] }` — en az bir alt koşul sağlanmalıdır (`OR`).
- **Değil (`NotCondition`):** `{ "not": { ... } }` — iç koşulun sonucunu tersine çevirir (`NOT`).

### Aksiyon Karar Değerleri (`action.decision`)
- `"ALLOW"` → İzin ver
- `"DENY"` → Reddet
- `"REQUIRE_APPROVAL"` → Onay gerektir (`approverRole` zorunludur)

---

## 5. Yerleşik Operatörler ve Hata Kodları

| Operatör | Açıklama | Beklenen Tip |
| :--- | :--- | :--- |
| `eq` | Katı eşitlik (sayısal tipler arası dönüşüm güvenli, string-sayı reddedilir) | Aynı tip veya sayısal |
| `neq` | Katı eşitsizlik | Aynı tip veya sayısal |
| `gt` / `gte` | Büyüktür / Büyük veya eşittir | Sayısal |
| `lt` / `lte` | Küçüktür / Küçük veya eşittir | Sayısal |
| `between` | Kapalı sayısal aralık (`[min, max]`) | Sayısal + 2 elemanlı sayısal dizi |
| `in` | Değerin koleksiyon içinde olması | Değer + dizi (string koleksiyon sayılmaz) |
| `contains` | Alt metin veya koleksiyon üyeliği | `string`/`string` veya `IEnumerable`/öğe |
| `startsWith` | Metin öneki kontrolü | `string` + `string` |
| `regex` | Düzenli ifade eşleşmesi (varsayılan 100 ms ReDoS zaman aşımı) | `string` + geçerli regex deseni |

### Standart Trace Hata Kodları
Motor çalışma anında çökmez; tüm uç durumları `NodeTrace.FailureReason` ve `Summary` içinde açıklar:
- `FIELD_MISSING`: İstenen alan veya ara nesne bağlamda yok / `null`.
- `TYPE_MISMATCH`: Örtük dönüşüm gerektiren uyumsuz tip (ör. `"100" gt 50`).
- `INVALID_RANGE`: `between` için `min > max`.
- `INVALID_REGEX` / `REGEX_TIMEOUT`: Bozuk regex veya ReDoS zaman aşımı.
- `INACTIVE_RULE`: Kuralın `effectiveFrom`/`effectiveTo` aralığı dışında kalması.
- `EMPTY_COMPOSITE`: Boş `all`/`any` düğümü.

---

## 6. Çakışma Çözümleme Politikaları (`conflictPolicy`)

| Politika | Değerlendirme Sırası | Kısa Devre | Nihai Karar Davranışı |
| :--- | :--- | :--- | :--- |
| `DENY_OVERRIDES` *(varsayılan)* | Azalan `priority` | İlk `DENY` eşleşmesinde | Herhangi bir `DENY` diğer tüm kararları ezer; yoksa `REQUIRE_APPROVAL` rolleri toplanır; yoksa `ALLOW`. |
| `FIRST_MATCH` | JSON tanım sırası | İlk eşleşen kuralda | İlk eşleşen kuralın kararı uygulanır. |
| `HIGHEST_PRIORITY` | Azalan `priority` | İlk eşleşen kuralda | En yüksek öncelikli eşleşen kural kazanır (düşük öncelikli `DENY` olsa bile). |
| `COLLECT_ALL` | Azalan `priority` | Yok (tüm kurallar çalışır) | Tüm eşleşen kural ID'leri, roller ve gerekçeler toplanır; nihai karar `DENY > REQUIRE_APPROVAL > ALLOW`. |

> **Default-Deny Kuralı:** Tüm politikalarda kural seti boşsa, kural setinin geçerlilik süresi dolmuşsa veya hiçbir kural eşleşmiyorsa motor **`DENY` (`DefaultApplied = true`)** döner.

---

## 7. Güvenlik, Performans ve Doğrulama Özeti

- **Güvenlik:** `eval` yoktur, derinlik (`MaxDepth = 10`) ve düğüm (`MaxNodesPerRule = 100`) sınırı vardır, `regex` zaman aşımı korumalıdır, varsayılan karar `default-deny`'dır.
- **Performans:** `RuleSetCache` + `CompiledRuleSet` ve `ObjectRuleContext` reflection önbelleği sayesinde sentetik benchmark testinde 10.000 tam değerlendirme (trace dahil) ~60–80 ms içinde tamamlanır (**100.000+ değerlendirme/sn**).
- **Test Kapsamı:** `tests/RuleEngine.Tests` altında 82 adet birim, entegrasyon, güvenlik, zaman, simülasyon, benchmark ve CLI testi bulunur (`dotnet test RuleEngine.sln`).

### Mimari Karar Kayıtları (ADR)
- [ADR-001: Neden `eval` Yerine Deklaratif AST?](adr/001-no-eval-declarative-ast.md)
- [ADR-002: Neden `Default-Deny` ve Katı Tip Kontrolü?](adr/002-default-deny-and-strict-types.md)
- [ADR-003: Neden Çakışma Çözümleme Politikaları Strateji Olarak Ayrıldı?](adr/003-pluggable-conflict-policies.md)
