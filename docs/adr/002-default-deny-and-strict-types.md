# ADR-002: Neden `Default-Deny` ve Katı Tip Kontrolü?

- **Durum:** Kabul Edildi
- **Tarih:** 2026-12-28

## Bağlam
Yetkilendirme ve finansal onay motorlarında en tehlikeli hatalar, kural eşleşmediğinde, bir alan eksik/null geldiğinde veya `"100" > 50` gibi örtük tip dönüşümlerinde sessizce yanlış onay (`ALLOW`) verilmesinden kaynaklanır.

## Karar
1. **Varsayılan Ret (`Default-Deny`):** Kural seti boşsa, süresi dolmuşsa veya hiçbir kural eşleşmiyorsa motor daima `DENY` ve `DefaultApplied = true` döner.
2. **Katı Tip Kontrolü:** Operatörler örtük tip dönüşümü yapmaz (ör. string `"100"` ile sayısal `100` eşit değildir). Uyumsuz tipte istisna fırlatmak yerine kontrollü `FAIL (TYPE_MISMATCH)` döner.
3. **Güvenli Alan Erişimi:** Eksik veya `null` ara düğümlerde `NullReferenceException` fırlatılmaz; kontrollü `FAIL (FIELD_MISSING)` trace'e işlenir.

## Gerekçe ve Sonuçlar
- **Fail-Closed Güvenlik:** Konfigürasyon hatası veya şema kayması yaşandığında sistem yetki sızdırmak yerine güvenli tarafta kalarak reddeder.
- **Hata Ayıklanabilirlik:** Sessiz hatalar yerine `FIELD_MISSING`, `TYPE_MISMATCH`, `INACTIVE_RULE`, `REGEX_TIMEOUT` gibi standart hata kodları doğrudan `Decision Trace` içinde görünür.
- **Takas (Trade-off):** Kurallar yazılırken veri tipleri (sayı vs. metin) tutarlı tanımlanmalıdır; ancak bu disiplin üretimde beklenmedik onay hatalarını önler.
