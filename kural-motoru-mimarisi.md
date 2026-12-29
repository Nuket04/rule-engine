# Kural Motoru (Rule Engine) ve Dinamik Yetkilendirme Sistemi — Mimari ve Geliştirme Rehberi

Bu doküman, tamamen sentetik verilerle ve dış bağımlılık olmadan, **30–45 dakikalık kesintiye açık çalışma bloklarında** geliştirilmek üzere tasarlanmış **Kural Motoru (Rule Engine) & Dinamik Yetkilendirme Sistemi** projesinin uçtan uca mimarisini, veri sözleşmelerini, tasarım desenlerini ve faz bazlı geliştirme yol haritasını içerir.

> [!IMPORTANT]
> **Tasarım Felsefesi:** Bu projenin amacı sıfırdan genel amaçlı bir programlama dili (Turing-complete DSL) yazmak değildir. Amaç; iş kurallarını koddan ayrıştıran, **deterministik**, **izlenebilir (explainable)**, **güvenli (default-deny)** ve kolay test edilebilir bir karar çekirdeği inşa etmektir.

---

## 1. Proje Vizyonu ve Kapsam Sınırları

Kurumsal uygulamalarda (finans, e-ticaret, İK, IAM) yetkilendirme ve onay kuralları zamanla iç içe geçmiş `if/else` bloklarına dönüşür. Bu proje, kuralları harici JSON tanımları olarak okuyup bir bağlam (context) nesnesine karşı değerlendiren ve **neden o kararın verildiğini adım adım açıklayan** yeniden kullanılabilir bir çekirdek kütüphane geliştirir.

### Kapsam İçi (In-Scope)
- JSON tabanlı deklaratif kural tanımlama ve şema doğrulama
- İç içe mantıksal gruplar (`AND` / `OR` / `NOT`) ve genişletilebilir operatörler
- Karar izi (*Decision Trace*): Hangi kuralın neden geçtiği veya kaldığı bilgisi
- Çakışma çözümleme politikaları (*deny-overrides*, *first-match*, *highest-priority*)
- Dinamik onay akışı yönlendirmesi (Chain of Responsibility)
- %100 lokal, sentetik verilerle deterministik birim ve uçtan uca testler

### Kapsam Dışı (Non-Goals — Over-Engineering Koruması)
- Görsel sürükle-bırak kural editörü (UI)
- Veritabanı, dağıtık cache veya mesaj kuyruğu zorunluluğu
- Kurallar içinde rastgele kod/script çalıştırma (`eval`, dinamik derleme)
- Dış API çağrısı yapan asenkron operatörler (çekirdek motor saf/pure kalmalıdır)

---

## 2. Mimari Genel Bakış

Sistem, her biri bağımsız test edilebilen 5 net katmandan oluşur. Veri akışı tek yönlü ve yan etkisizdir (stateless evaluation).

```mermaid
flowchart LR
    A["JSON Kural Tanımı"] --> B["Parser ve Şema Doğrulayıcı"]
    B --> C["Kural Ağacı (Composite AST)"]
    D["Sentetik Bağlam (Context)"] --> E["Değerlendirme Motoru (Strategy)"]
    C --> E
    E --> F["Onay Hattı (Chain of Responsibility)"]
    F --> G["Karar ve Gerekçe İzi (Decision Trace)"]
```

### Bileşen Sorumlulukları

| Katman | Sorumluluk | Kullanılan Desen |
| :--- | :--- | :--- |
| **Parser & Validator** | JSON'ı okur, sözdizimi/tip/derinlik kontrolü yapar ve immutable kural ağacı üretir. | Factory, Builder |
| **Rule AST (Ağaç)** | Tekil koşulları ve mantıksal grupları (`all`, `any`, `not`) tek tip arayüzle temsil eder. | Composite, Specification |
| **Operator Registry** | `eq`, `neq`, `gt`, `gte`, `lt`, `in`, `contains`, `regex` gibi karşılaştırmaları yürütür. | Strategy, Registry |
| **Evaluation Engine** | Bağlamdan alan okur, operatörleri çalıştırır ve her düğüm için iz (trace) toplar. | Interpreter (Hafif), Visitor |
| **Approval Pipeline** | Eşleşen kuralların aksiyonlarını öncelik ve çakışma politikasına göre nihai karara bağlar. | Chain of Responsibility |

---

## 3. Çekirdek Veri Sözleşmeleri (Sentetik Örnek)

Dil bağımsız ilerleyebilmek için örnek senaryo olarak **Sentetik Masraf Onay ve Yetkilendirme Sistemi** (`ExpenseRequest`) seçilmiştir.

### 3.1. Girdi Bağlamı (Context)
```json
{
  "requestId": "EXP-2026-0042",
  "amount": 18500,
  "currency": "TRY",
  "department": "Engineering",
  "requesterRole": "SeniorDeveloper",
  "isWeekend": false,
  "hasReceipt": true
}
```

### 3.2. JSON Kural Tanımı
```json
{
  "version": "1.0",
  "conflictPolicy": "DENY_OVERRIDES",
  "rules": [
    {
      "id": "R-001",
      "name": "Faturasız Yüksek Tutar Reddi",
      "priority": 100,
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

### 3.3. Çıktı Sözleşmesi (Decision & Explainable Trace)
Motor sadece `true/false` dönmez; denetim (audit) ve hata ayıklama için kararın izini de üretir:

```json
{
  "decision": "REQUIRE_APPROVAL",
  "approverRoles": ["EngineeringManager"],
  "matchedRuleIds": ["R-002"],
  "defaultApplied": false,
  "trace": [
    {
      "ruleId": "R-001",
      "matched": false,
      "details": "all -> [amount(18500) gt 5000: PASS, hasReceipt(true) eq false: FAIL]"
    },
    {
      "ruleId": "R-002",
      "matched": true,
      "details": "all -> [department(Engineering) in [Engineering,Platform]: PASS, amount(18500) gt 10000: PASS, not(requesterRole eq VP): PASS]"
    }
  ]
}
```

---

## 4. Önerilen Modül ve Klasör Yapısı

Hangi dili (C#, TypeScript, Go, Java, Python) seçerseniz seçin, aşağıdaki modül sınırları parçalı çalışmada bağlamı korumanızı sağlar:

```text
rule-engine/
├── src/
│   ├── domain/
│   │   ├── context          # Bağlam nesnesi ve güvenli alan okuyucu (dot-notation destekli)
│   │   ├── ast              # ConditionNode, LeafCondition, CompositeCondition (All/Any/Not)
│   │   ├── rule             # Rule, Action, RuleSet, ConflictPolicy
│   │   └── result           # EvaluationResult, NodeTrace, RuleTrace
│   ├── operators/
│   │   ├── registry         # OperatorRegistry (yeni operatör kaydı)
│   │   └── built-ins        # eq, neq, gt, gte, lt, lte, in, contains, startsWith, regex
│   ├── parser/
│   │   ├── json-parser      # JSON -> RuleSet AST dönüşümü
│   │   └── validator        # Şema, derinlik limiti, bilinmeyen operatör doğrulaması
│   ├── engine/
│   │   └── evaluator        # Kural ağacını yürüten saf değerlendirici
│   └── pipeline/
│       └── resolver         # Çakışma politikaları ve onay zinciri (Chain of Responsibility)
├── tests/
│   ├── fixtures/            # Sentetik JSON kural setleri ve örnek talepler
│   ├── unit/                # Her operatör ve düğüm için küçük, izole testler
│   └── integration/         # Uçtan uca senaryo ve edge-case testleri
└── docs/
    └── adr/                 # Mimari Karar Kayıtları (Architecture Decision Records)
```

---

## 5. Uçtan Uca Geliştirme Yol Haritası (12 Oturum × 30–45 dk)

Her oturum bağımsız, **commit edilebilir** ve tek bir somut çıktıya odaklanır.

### Faz 1: Çekirdek Motor — MVP (Oturum 1–3)
- **Oturum 1 — Veri Sözleşmesi ve İlk Operatörler (45 dk):** Proje iskeleti, sentetik `ExpenseRequest` modeli, `IOperatorStrategy` arayüzü, `eq` / `gt` / `in` operatörleri ve 4 temel unit test.
- **Oturum 2 — Kompozit Ağaç ve JSON Yükleyici (45 dk):** `All` / `Any` / `Not` özyinelemeli (recursive) düğümleri, JSON `RuleParser` ve hangi alt koşulun kaldığını gösteren temel `NodeTrace` çıktısı.
- **Oturum 3 — Onay Hattı ve Güvenli Varsayılanlar (45 dk):** `ApprovalPipeline` (Chain of Responsibility), öncelik sırası, `DENY` durumunda kısa devre (short-circuit), boş kural setinde `default-deny` davranışı ve MVP README özeti.

### Faz 2: Dayanıklılık ve Doğrulama (Oturum 4–6)
- **Oturum 4 — Parser Doğrulama ve Koruma Kalkanları (45 dk):** Kural yükleme anında (load-time) doğrulama: bilinmeyen operatör reddi, maksimum iç içe geçme derinliği (ör. `maxDepth = 10`), boş `all/any` bloklarının kontrolü.
- **Oturum 5 — Güvenli Alan Okuma ve Tip Tutarlılığı (45 dk):** İç içe alan erişimi (`user.department.code`), eksik/null alan politikası (hata fırlatmak yerine kontrollü `FAIL` + trace açıklaması), sayısal/metin tip uyuşmazlığı testleri.
- **Oturum 6 — Operatör Kütüphanesini Genişletme (45 dk):** `neq`, `gte`, `lte`, `between`, `contains`, `startsWith` ve zaman aşımı korumalı `regex` operatörlerinin eklenmesi + kapsamlı parametrik testler.

### Faz 3: İleri Mimari Özellikler (Oturum 7–10)
- **Oturum 7 — Çakışma Çözümleme Politikaları (45 dk):** `DENY_OVERRIDES`, `FIRST_MATCH`, `HIGHEST_PRIORITY` ve `COLLECT_ALL` stratejilerinin ayrıştırılıp test edilmesi.
- **Oturum 8 — Kural Versiyonlama ve Geçerlilik Tarihleri (45 dk):** Kural seti versiyonu (`version`), etkin tarih aralığı (`effectiveFrom` / `effectiveTo`) ve test edilebilirlik için `IClock` (deterministik saat enjeksiyonu).
- **Oturum 9 — Simülasyon (Dry-Run) ve Etki Analizi (45 dk):** Eski kural seti (`v1`) ile yeni kural setini (`v2`) aynı 100 sentetik talep üzerinde çalıştırıp hangi taleplerin kararının değiştiğini raporlayan `DiffSimulator`.
- **Oturum 10 — Performans ve Derlenmiş/Önbellekli Kurallar (45 dk):** JSON'ın her istekte değil başlangıçta bir kez parse edilip immutable AST olarak bellekte tutulması ve basit bir sentetik benchmark (ör. 10.000 değerlendirme/sn ölçümü).

### Faz 4: Paketleme ve Portföy Sunumu (Oturum 11–12)
- **Oturum 11 — İnce CLI Sargısı (Opsiyonel Arayüz) (45 dk):** `evaluate --rules rules.json --input request.json` ve `diff --old v1.json --new v2.json --dataset sample.json` komutlarını çalıştıran ince bir CLI katmanı.
- **Oturum 12 — Mimari Karar Kayıtları (ADR) ve Final Dokümantasyon (45 dk):** Neden `eval` kullanılmadığı, neden `default-deny` seçildiği ve neden çakışma politikalarının ayrıldığına dair 3 kısa ADR + temiz `README.md`.

---

## 6. Kritik Mühendislik Riskleri ve Önlemler

> [!WARNING]
> Kural motorlarında en sık yapılan hatalar mantık hatalarından çok **güvenlik ve uç durum (edge-case)** ihmallerinden kaynaklanır.

| Risk | Neden Tehlikeli? | Mimari Önlem |
| :--- | :--- | :--- |
| **Sonsuz / Aşırı Derin Özyineleme** | Hatalı veya kötü niyetli JSON ağacı `StackOverflow` yaratabilir. | Parser aşamasında sabit `MAX_DEPTH` (ör. 10) ve `MAX_NODES` (ör. 100) sınırı koy. |
| **Tip Uyuşmazlığı (Type Mismatch)** | `"100" > 50` gibi örtük dönüşümler sessiz ve yanlış kararlara yol açar. | Katı tip kontrolü uygula; uyumsuz tipte sessizce `false` dön ve trace'e `"TYPE_MISMATCH"` yaz. |
| **Eksik veya `null` Alanlar** | İstek nesnesinde beklenen alan gelmezse `NullReference` ile motor çökebilir. | Güvenli okuyucu kullan; eksik alan durumunda kural eşleşmez ve trace'e `"FIELD_MISSING"` kaydedilir. |
| **Açıkta Bırakılan Varsayılan** | Hiçbir kural eşleşmediğinde yanlışlıkla onay (`ALLOW`) vermek kritik güvenlik açığıdır. | Varsayılan karar daima **`DEFAULT_DENY`** olmalıdır. |
| **ReDoS (Kötü Regex)** | Felaket geri izlemeli (catastrophic backtracking) regex CPU'yu kilitleyebilir. | Regex operatörüne kısa timeout uygula veya basit glob/substring operatörlerini tercih et. |

---

## 7. Parçalı Çalışma İçin Oturum Kapatma Disiplini

Ofiste acil iş çıktığında yarım kalan kodu ertesi gün 2 dakikada devralabilmek için her oturumun son 5 dakikasında şu 3 adımı uygulayın:

1. **Testleri Yeşilde Bırakın:** Yarım kalan bir özelliğiniz varsa o testi geçici olarak `skip` işaretleyip not düşün, ana dalı kırık bırakmayın.
2. **Küçük ve Anlamlı Commit Atın:** Örn. `feat(operators): add 'in' operator with null-safe tests`.
3. **Tek Satırlık Devir Notu Yazın:** Proje kökünde basit bir `NEXT.md` dosyasına *"Sıradaki 30 dk: `NotCondition` düğümü + trace formatı"* yazıp kapatın.
