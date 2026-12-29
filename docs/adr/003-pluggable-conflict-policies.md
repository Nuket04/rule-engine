# ADR-003: Neden Çakışma Çözümleme Politikaları Strateji Olarak Ayrıldı?

- **Durum:** Kabul Edildi
- **Tarih:** 2026-12-28

## Bağlam
Gerçek iş kurallarında aynı istek birden fazla kuralı aynı anda tetikleyebilir (ör. biri `ALLOW`, diğeri `REQUIRE_APPROVAL`, bir diğeri `DENY`). Çakışma mantığı değerlendirme döngüsünün içine gömülürse farklı iş birimleri veya senaryolar için motoru değiştirmeden uyarlamak zorlaşır.

## Karar
Çakışma çözümleme mantığı `IConflictResolutionStrategy` arayüzü ile değerlendiriciden ayrılmıştır. Her kural seti kendi `conflictPolicy` değerini bildirir ve 4 yerleşik stratejiden birini kullanır:
- `DENY_OVERRIDES` (varsayılan): Öncelik sırasıyla çalışır; herhangi bir `DENY` kısa devre yapar ve diğer kararları ezer.
- `FIRST_MATCH`: Tanım sırasını korur; ilk eşleşen kuralda kısa devre yapar.
- `HIGHEST_PRIORITY`: En yüksek öncelikli eşleşen kuralı seçer ve kısa devre yapar.
- `COLLECT_ALL`: Kısa devre yapmadan tüm kuralları çalıştırıp eşleşen tüm rol ve gerekçeleri toplar.

## Gerekçe ve Sonuçlar
- **Açık/Kapalı İlkesi (OCP):** Yeni bir çakışma politikası eklemek için `RuleEvaluator` veya `ApprovalPipeline` değiştirilmez.
- **Tek Sorumluluk:** Sıralama (`OrderRules`), kısa devre (`ShouldShortCircuit`) ve nihai karar üretimi (`Resolve`) tek bir strateji sınıfında toplanmıştır.
- **Test Edilebilirlik:** Her politika izole senaryolarla deterministik olarak doğrulanabilir ve `DiffSimulator` ile politika değişikliğinin etkisi üretim öncesi ölçülebilir.
