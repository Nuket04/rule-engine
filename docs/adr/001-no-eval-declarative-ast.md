# ADR-001: Neden `eval` / Dinamik Kod Çalıştırma Yerine Deklaratif AST?

- **Durum:** Kabul Edildi
- **Tarih:** 2026-12-28

## Bağlam
Kuralları harici JSON/metin dosyalarından yükleyen sistemlerde iki yaygın yaklaşım vardır: (1) Roslyn/scripting/JS `eval` ile dinamik kod derlemek, (2) kısıtlı bir deklaratif JSON şemasını immutable bir soyut sözdizimi ağacına (Composite AST) dönüştürmek.

## Karar
Çekirdek kural motorunda **hiçbir şekilde dinamik kod derleme veya `eval` kullanılmayacaktır**. Tüm kurallar `all` / `any` / `not` ve kayıtlı `IOperatorStrategy` yaprak düğümlerinden oluşan immutable bir AST (`ConditionNode`) olarak temsil edilir ve `RuleSetValidator` tarafından yükleme anında (`MaxDepth`, `MaxNodesPerRule`, `UNKNOWN_OPERATOR`) doğrulanır.

## Gerekçe ve Sonuçlar
- **Güvenlik:** Kurallar kullanıcı veya harici konfigürasyon kaynaklı olsa dahi keyfi kod çalıştırma (RCE), sonsuz döngü veya bellek/CPU tüketimi riskleri ortadan kalkar.
- **Açıklanabilirlik (Explainability):** AST üzerindeki her düğüm (`NodeTrace`) adım adım izlenebilir; kara kutu `bool` yerine hangi alt koşulun neden kaldığı raporlanabilir.
- **Determinizm ve Performans:** Yan etkisiz (pure) değerlendirme ve bir kez parse edilip `CompiledRuleSet` olarak önbellekleme sayesinde ~170.000+ değerlendirme/sn hızına ulaşılır.
- **Takas (Trade-off):** Turing-complete bir dil değildir; çok özel yeni bir karşılaştırma gerektiğinde geliştirici kontrollü bir `IOperatorStrategy` ekleyip `OperatorRegistry`'ye kaydetmelidir.
